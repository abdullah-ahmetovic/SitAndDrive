using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;
using Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;
using Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Market.Infrastructure.Common;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class RefundPaymentTests
{
    private const int OwnerPersonId = 10;
    private const int ReservationId = 1;
    private const int UsdCurrencyId = 3; // see StaticDataSeeder
    private const decimal Total = 409.50m;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 20, 9, 0, 0, TimeSpan.Zero));

    private sealed class FakeCurrentUser(int? userId, bool isAdmin = false) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => isAdmin;
    }

    /// <summary>
    /// Static seed (KM, EUR = 1.95583 KM) plus USD at 1.80 KM from 1 Jan 2030,
    /// and one unpaid invoice of 409.50 KM.
    /// </summary>
    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new DatabaseContext(options, _clock);
        context.Database.EnsureCreated(); // applies HasData from StaticDataSeeder

        context.ExchangeRates.Add(new ExchangeRateEntity
        {
            CurrencyId = UsdCurrencyId,
            RateToBase = 1.80m,
            ValidFromUtc = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Source = "Test"
        });

        // The invoice query reads the car and the customer's name.
        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "VW" });
        context.CarModels.Add(new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" });
        context.Cars.Add(new Car { Id = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A11-B-222", Vin = "V", Color = "C", DailyPrice = 81.90m });
        context.People.Add(new Person { Id = OwnerPersonId, FirstName = "Test", LastName = "Owner", Email = "owner@test.ba", PhoneNumber = "061", PasswordHash = "x" });
        context.Customers.Add(new Customer { Id = 1, PersonId = OwnerPersonId, DriverLicenseNumber = "DL-1" });
        context.Reservations.Add(new Reservation
        {
            Id = ReservationId,
            FirmId = 7,
            CarId = 1,
            CustomerId = 1,
            PlannedPickupDate = new DateTime(2030, 6, 10),
            DaysCount = 5,
            Status = ReservationStatus.Completed
        });
        context.Invoices.Add(new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Owner", Id = 1, FirmId = 7, ReservationId = ReservationId, BasePrice = Total, DaysUsed = 5, TotalPrice = Total });
        context.SaveChanges();

        return context;
    }

    private async Task PayIn(DatabaseContext context, string currency, PaymentMethod method = PaymentMethod.Cash)
    {
        var converter = new CurrencyConverter(context, _clock);
        await new ChangeInvoiceCurrencyCommandHandler(context, new FakeCurrentUser(OwnerPersonId), converter)
            .Handle(new ChangeInvoiceCurrencyCommand(ReservationId, currency), default);
        var shown = await GetInvoice(context); // the admin pays the amount shown on the invoice
        await new PayInvoiceCommandHandler(context, converter, _clock)
            .Handle(new PayInvoiceCommand(ReservationId,
                new PayInvoiceRequestDto(method, method == PaymentMethod.Card ? 123456 : null, shown.AmountDue!.Value, shown.CurrencyCode)), default);
    }

    private Task<int> Refund(DatabaseContext context, decimal amount, string reason = "Auto vraceno ranije") =>
        new RefundPaymentCommandHandler(context, _clock)
            .Handle(new RefundPaymentCommand(ReservationId, new RefundPaymentRequestDto(amount, reason)), default);

    private Task<InvoiceDto> GetInvoice(DatabaseContext context) =>
        new GetInvoiceQueryHandler(context, new FakeCurrentUser(OwnerPersonId), new CurrencyConverter(context, _clock))
            .Handle(new GetInvoiceQuery(ReservationId), default);

    [Fact]
    public async Task Refund_WholeKmPayment_SavesRefundWithRateOne()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "BAM");

        var id = await Refund(context, Total);

        var refund = context.Transactions.Single(x => x.Id == id);
        Assert.Equal(TransactionType.Refund, refund.Type);
        Assert.Equal(CurrencyEntity.BaseCurrencyId, refund.CurrencyId);
        Assert.Equal(Total, refund.Amount);
        Assert.Equal(1m, refund.ExchangeRate);
        Assert.Equal(Total, refund.AmountInBase);
        Assert.Equal(PaymentMethod.Cash, refund.PaymentMethod);
        Assert.Equal("Auto vraceno ranije", refund.Reason);
    }

    [Fact]
    public async Task Refund_PartOfEurPayment_UsesThePaymentCurrencyAndRate()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "EUR", PaymentMethod.Card); // 409.50 KM = 209.37 EUR

        var id = await Refund(context, 50m);

        // 50 of 209.37 EUR paid = 409.50 KM × 50 / 209.37 = 97.7934 → 97.79 KM
        var refund = context.Transactions.Single(x => x.Id == id);
        Assert.Equal(2, refund.CurrencyId);
        Assert.Equal(50m, refund.Amount);
        Assert.Equal(1.95583m, refund.ExchangeRate);
        Assert.Equal(97.79m, refund.AmountInBase);
        Assert.Equal(PaymentMethod.Card, refund.PaymentMethod);

        var invoice = await GetInvoice(context);
        Assert.Equal(50m, invoice.RefundedAmount);
        Assert.Equal(159.37m, invoice.RefundableAmount);
    }

    [Fact]
    public async Task Refund_KeepsThePaymentRate_WhenTheRateChangesLater()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "USD"); // 409.50 / 1.80 = 227.50 USD

        context.ExchangeRates.Add(new ExchangeRateEntity
        {
            CurrencyId = UsdCurrencyId,
            RateToBase = 1.50m,
            ValidFromUtc = new DateTime(2030, 6, 21, 0, 0, 0, DateTimeKind.Utc),
            Source = "Test"
        });
        context.SaveChanges();
        _clock.SetUtcNow(new DateTimeOffset(2030, 6, 25, 9, 0, 0, TimeSpan.Zero));

        var id = await Refund(context, 100m);

        var refund = context.Transactions.Single(x => x.Id == id);
        Assert.Equal(1.80m, refund.ExchangeRate);
        Assert.Equal(180m, refund.AmountInBase);
    }

    [Fact]
    public async Task Refund_TheRestAfterPartialRefunds_ReturnsExactlyThePaidKm()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "EUR"); // 209.37 EUR = 409.50 KM

        await Refund(context, 100m);           // 409.50 × 100 / 209.37 = 195.59 KM
        var lastId = await Refund(context, 109.37m);

        // All refunds together are the whole payment, so the KM is 409.50 in total: the last refund
        // gets 409.50 - 195.59 = 213.91 KM and the refunds add up exactly to the payment.
        var refunds = context.Transactions.Where(x => x.Type == TransactionType.Refund).ToList();
        Assert.Equal(213.91m, refunds.Single(x => x.Id == lastId).AmountInBase);
        Assert.Equal(Total, refunds.Sum(x => x.AmountInBase));

        var invoice = await GetInvoice(context);
        Assert.Equal(0m, invoice.RefundableAmount);
    }

    [Fact]
    public void ManySmallRefunds_NeverGoNegative_AndEndAtThePaymentKm()
    {
        // 10.00 EUR paid = 19.56 KM. One cent EUR is 0.0196 KM: rounded on its own every refund would be
        // 0.02 KM, and 1000 refunds would be 20.00 KM, more than was paid.
        var payment = new Transaction { Amount = 10.00m, AmountInBase = 19.56m, ExchangeRate = 1.95583m };
        decimal refunded = 0m, refundedInBase = 0m;

        for (var i = 0; i < 1000; i++)
        {
            var km = RefundPaymentCommandHandler.RefundInBase(payment, refunded, 0.01m, refundedInBase);
            Assert.True(km >= 0m, $"refund {i + 1} has {km} KM");
            refunded += 0.01m;
            refundedInBase += km;
        }

        Assert.Equal(10.00m, refunded);
        Assert.Equal(19.56m, refundedInBase);
    }

    [Fact]
    public async Task SmallPartialRefunds_ThenTheRest_AddUpToThePayment()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "EUR"); // 209.37 EUR = 409.50 KM

        for (var i = 0; i < 7; i++)
            await Refund(context, 0.01m);
        await Refund(context, 209.30m);

        var refunds = context.Transactions.Where(x => x.Type == TransactionType.Refund).ToList();
        Assert.All(refunds, x => Assert.True(x.AmountInBase >= 0m));
        Assert.Equal(Total, refunds.Sum(x => x.AmountInBase));
    }

    [Fact]
    public async Task Refund_MoreThanIsLeft_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        await PayIn(context, "BAM");
        await Refund(context, 400m);

        await Assert.ThrowsAsync<MarketConflictException>(() => Refund(context, 10m));
        Assert.Single(context.Transactions.Where(x => x.Type == TransactionType.Refund));
    }

    [Fact]
    public async Task Refund_UnpaidInvoice_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketConflictException>(() => Refund(context, 10m));
    }

    [Fact]
    public async Task Refund_MissingInvoice_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        var handler = new RefundPaymentCommandHandler(context, _clock);

        await Assert.ThrowsAsync<MarketNotFoundException>(() => handler.Handle(
            new RefundPaymentCommand(99, new RefundPaymentRequestDto(10m, "Test")), default));
    }

    [Theory]
    [InlineData(10, "Razlog", true)]
    [InlineData(0, "Razlog", false)]
    [InlineData(-5, "Razlog", false)]
    [InlineData(10.555, "Razlog", false)]
    [InlineData(10, "", false)]
    [InlineData(10, "   ", false)]
    public void Validator_ChecksAmountAndReason(decimal amount, string reason, bool isValid)
    {
        var result = new RefundPaymentCommandValidator()
            .Validate(new RefundPaymentCommand(ReservationId, new RefundPaymentRequestDto(amount, reason)));

        Assert.Equal(isValid, result.IsValid);
    }

    [Fact]
    public void Validator_ReasonLongerThanMax_IsInvalid()
    {
        var result = new RefundPaymentCommandValidator()
            .Validate(new RefundPaymentCommand(ReservationId, new RefundPaymentRequestDto(10m, new string('x', 201))));

        Assert.False(result.IsValid);
    }
}
