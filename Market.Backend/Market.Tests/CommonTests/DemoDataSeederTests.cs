using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;
using Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Market.Infrastructure.Common;
using Market.Infrastructure.Database.Seeders;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CommonTests;

/// <summary>
/// The demo rentals of the Development environment must follow the same rules as real ones,
/// so the real handlers can close, pay, approve and refund them on the first day.
/// </summary>
public class DemoDataSeederTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 15, 8, 0, 0, TimeSpan.Zero));
    private readonly DateTime _today = new(2030, 6, 15); // 10:00 in BiH

    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => true;
    }

    public DemoDataSeederTests() => _clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

    private async Task<DatabaseContext> SeededContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new DatabaseContext(options, _clock);
        context.Database.EnsureCreated(); // cars and currencies from StaticDataSeeder
        await DynamicDataSeeder.SeedAsync(context, new PasswordHasher<Person>());
        await DemoDataSeeder.SeedAsync(context, _clock);
        return context;
    }

    private static Task<Reservation> Single(DatabaseContext context, ReservationStatus status) =>
        context.Reservations.SingleAsync(x => x.Status == status);

    [Fact]
    public async Task FirstStart_AddsReservationsInEveryStatus()
    {
        await using var context = await SeededContext();

        var byStatus = (await context.Reservations.Select(x => x.Status).ToListAsync())
            .GroupBy(x => x)
            .ToDictionary(x => x.Key, x => x.Count());

        Assert.Equal(4, byStatus[ReservationStatus.Completed]);
        Assert.Equal(1, byStatus[ReservationStatus.Approved]);
        Assert.Equal(1, byStatus[ReservationStatus.Pending]);
        Assert.Equal(1, byStatus[ReservationStatus.Cancelled]);
        Assert.Equal(1, byStatus[ReservationStatus.Rejected]);
        Assert.Equal(1, await context.CarReviews.CountAsync());
    }

    [Fact]
    public async Task SecondStart_AddsNothing()
    {
        await using var context = await SeededContext();

        await DemoDataSeeder.SeedAsync(context, _clock);

        Assert.Equal(9, await context.Reservations.CountAsync());
        Assert.Equal(5, await context.Transactions.CountAsync());
    }

    [Fact]
    public async Task Invoices_FollowTheBillingAndPaymentRules()
    {
        await using var context = await SeededContext();
        var now = _clock.GetUtcNow().UtcDateTime;

        var invoices = await context.Invoices
            .Include(x => x.Reservation)
            .Include(x => x.Transactions)
            .Include(x => x.Currency)
            .ToListAsync();

        Assert.Equal(4, invoices.Count);
        foreach (var invoice in invoices)
        {
            Assert.Equal(invoice.DaysUsed * invoice.Reservation.DailyPrice, invoice.BasePrice);
            Assert.Equal(invoice.BasePrice - invoice.Discount, invoice.TotalPrice);

            var payment = invoice.Transactions.Single(x => x.Type == TransactionType.Payment);
            Assert.Equal(invoice.TotalPrice, payment.AmountInBase);
            Assert.Equal(invoice.CurrencyId, payment.CurrencyId);
            Assert.Equal(Math.Round(invoice.TotalPrice / payment.ExchangeRate, 2, MidpointRounding.AwayFromZero), payment.Amount);
            Assert.True(payment.PaidAt <= now);

            var refunded = invoice.Transactions.Where(x => x.Type == TransactionType.Refund).Sum(x => x.Amount);
            Assert.True(refunded <= payment.Amount);
        }

        var euro = invoices.Single(x => x.Currency.Code == "EUR");
        Assert.Equal(450m, euro.TotalPrice); // 4 days x 120 KM - 30 KM discount
        Assert.Equal(230.08m, euro.Transactions.Single(x => x.Type == TransactionType.Payment).Amount);
        Assert.Equal(ExchangeRateEntity.EurRateToBam, euro.Transactions.Single(x => x.Type == TransactionType.Refund).ExchangeRate);
    }

    [Fact]
    public async Task NoDemoMoment_IsInTheFuture()
    {
        await using var context = await SeededContext();
        var now = _clock.GetUtcNow().UtcDateTime;

        var reservations = await context.Reservations.ToListAsync();

        Assert.All(reservations, x => Assert.True(x.ReservationDate <= now));
        Assert.All(reservations.Where(x => x.ApprovedAtUtc.HasValue), x => Assert.True(x.ApprovedAtUtc <= now));
        Assert.All(reservations.Where(x => x.CancelledAtUtc.HasValue), x => Assert.True(x.CancelledAtUtc <= now));
        Assert.All(reservations.Where(x => x.RejectedAtUtc.HasValue), x => Assert.True(x.RejectedAtUtc <= now));
    }

    [Fact]
    public async Task TheApprovedRental_CanBeClosedAndPaidToday()
    {
        await using var context = await SeededContext();
        var rental = await Single(context, ReservationStatus.Approved);

        await new CloseReservationCommandHandler(context, _clock).Handle(
            new CloseReservationCommand(rental.Id, new CloseReservationRequestDto { ReturnedDate = _today }), default);
        await new PayInvoiceCommandHandler(context, new CurrencyConverter(context, _clock), _clock).Handle(
            new PayInvoiceCommand(rental.Id, new PayInvoiceRequestDto(PaymentMethod.Cash, null,
                (await context.Invoices.SingleAsync(x => x.ReservationId == rental.Id)).TotalPrice, "BAM")), default);

        var invoice = await context.Invoices.Include(x => x.Transactions).SingleAsync(x => x.ReservationId == rental.Id);
        Assert.Equal(2, invoice.DaysUsed); // picked up two days ago
        Assert.Equal(invoice.TotalPrice, invoice.Transactions.Single().AmountInBase);
    }

    [Fact]
    public async Task ThePendingReservation_CanBeApproved()
    {
        await using var context = await SeededContext();
        var pending = await Single(context, ReservationStatus.Pending);
        var admin = await context.Employees.Include(x => x.Person).SingleAsync(x => x.Person.Email == "admin@sitdrive.ba");

        await new ApproveReservationCommandHandler(context, new FakeCurrentUser(admin.PersonId), _clock)
            .Handle(new ApproveReservationCommand(pending.Id), default);

        Assert.Equal(ReservationStatus.Approved, (await context.Reservations.SingleAsync(x => x.Id == pending.Id)).Status);
    }

    [Fact]
    public async Task TheRestOfTheEuroPayment_CanBeRefunded()
    {
        await using var context = await SeededContext();
        var euro = await context.Invoices.SingleAsync(x => x.Currency.Code == "EUR");

        // 230.08 EUR paid, 20 EUR already returned.
        await new RefundPaymentCommandHandler(context, _clock).Handle(
            new RefundPaymentCommand(euro.ReservationId, new RefundPaymentRequestDto(210.08m, "Test")), default);

        var refunds = await context.Transactions
            .Where(x => x.InvoiceId == euro.Id && x.Type == TransactionType.Refund)
            .ToListAsync();
        Assert.Equal(230.08m, refunds.Sum(x => x.Amount));
        Assert.Equal(450m, refunds.Sum(x => x.AmountInBase)); // the last refund takes the KM that is left
    }
}
