using Market.Application.Abstractions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CancelReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ConcurrencyTests;

/// <summary>
/// Two requests at the same moment: the second request runs completely after the first one has read
/// the data and before it saves (an interceptor pauses the first SaveChanges). Without the Version check
/// both requests would be saved; with it, the first one gets DbUpdateConcurrencyException (409 in the API).
/// SQL Server then rolls back the whole save. The InMemory test database has no transactions and may keep
/// a part of the refused save, so these tests check the refused save and not the rows left behind.
/// </summary>
public class ConcurrentRequestsTests
{
    private const int FirmId = 7;
    private const int AdminPersonId = 1;
    private const int CustomerPersonId = 10;
    private const int CarId = 1;

    private readonly InMemoryDatabaseRoot _root = new();
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 1, 9, 0, 0, TimeSpan.Zero));

    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => userId == AdminPersonId;
    }

    /// <summary>Runs the other request once, just before this context saves.</summary>
    private sealed class RunBeforeSave(Func<Task> otherRequest) : SaveChangesInterceptor
    {
        private bool _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done)
            {
                _done = true;
                await otherRequest();
            }

            return result;
        }
    }

    public ConcurrentRequestsTests()
    {
        using var context = NewContext();

        context.ApplicationSettings.Add(new ApplicationSettings { FirmId = FirmId, MinRentalDays = 1, MaxRentalDays = 30, CancellationHoursBeforePickup = 24 });
        context.Employees.Add(new Employee { Id = 1, FirmId = FirmId, PersonId = AdminPersonId, NationalIdNumber = "1" });
        context.Customers.Add(new Customer { Id = 1, FirmId = FirmId, PersonId = CustomerPersonId, DriverLicenseNumber = "DL-1" });
        context.Cars.Add(new Car { Id = CarId, FirmId = FirmId, LicensePlate = "A11-B-222", Vin = "V1", Color = "C", DailyPrice = 50m, Status = EntityStatus.Active });

        // Two pending reservations of the same car on overlapping days (10-13 and 12-14 June).
        context.Reservations.AddRange(
            Reservation(2, new DateTime(2030, 6, 10), 3, ReservationStatus.Pending),
            Reservation(3, new DateTime(2030, 6, 12), 2, ReservationStatus.Pending),
            // A finished rental with an invoice of 100 KM, paid in KM.
            Reservation(4, new DateTime(2030, 5, 10), 2, ReservationStatus.Completed));
        context.Invoices.Add(new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Kupac", Id = 4, FirmId = FirmId, ReservationId = 4, BasePrice = 100m, DaysUsed = 2, TotalPrice = 100m });
        context.Transactions.Add(new Transaction
        {
            FirmId = FirmId, InvoiceId = 4, Type = TransactionType.Payment, CurrencyId = 1,
            Amount = 100m, ExchangeRate = 1m, AmountInBase = 100m, PaidAt = new DateTime(2030, 5, 12), PaymentMethod = PaymentMethod.Cash
        });

        context.SaveChanges();
    }

    private DatabaseContext NewContext(Func<Task>? beforeSave = null)
    {
        var builder = new DbContextOptionsBuilder<DatabaseContext>().UseInMemoryDatabase(_databaseName, _root);

        if (beforeSave is not null)
            builder.AddInterceptors(new RunBeforeSave(beforeSave));

        return new DatabaseContext(builder.Options, _clock);
    }

    private static Reservation Reservation(int id, DateTime pickup, int days, ReservationStatus status) => new()
    {
        Id = id,
        FirmId = FirmId,
        CarId = CarId,
        CustomerId = 1,
        PlannedPickupDate = pickup,
        DaysCount = days,
        DailyPrice = 50m,
        Status = status
    };

    private Task<int> Refund(DatabaseContext context, decimal amount) =>
        new RefundPaymentCommandHandler(context, _clock)
            .Handle(new RefundPaymentCommand(4, new RefundPaymentRequestDto(amount, "Test")), default);

    private Task Approve(DatabaseContext context, int reservationId) =>
        new ApproveReservationCommandHandler(context, new FakeCurrentUser(AdminPersonId), _clock)
            .Handle(new ApproveReservationCommand(reservationId), default);

    private Task Cancel(DatabaseContext context, int reservationId) =>
        new CancelReservationCommandHandler(context, new FakeCurrentUser(CustomerPersonId), _clock)
            .Handle(new CancelReservationCommand(reservationId), default);

    private Task<int> Create(DatabaseContext context) =>
        new CreateReservationCommandHandler(context, new FakeCurrentUser(CustomerPersonId), _clock)
            .Handle(new CreateReservationCommand(CarId, new DateTime(2030, 7, 1), new DateTime(2030, 7, 3)), default);

    [Fact]
    public async Task Refund_TwoAtTheSameMoment_OnlyOneIsSaved()
    {
        // Both requests see 100 KM that can be returned and both want to return 80 KM.
        using var second = NewContext();
        using var first = NewContext(beforeSave: () => Refund(second, 80m));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Refund(first, 80m));
    }

    [Fact]
    public async Task Approve_TwoOverlappingReservationsAtTheSameMoment_OnlyOneIsApproved()
    {
        // Two admins: one approves 10-13 June, the other 12-14 June of the same car.
        using var second = NewContext();
        using var first = NewContext(beforeSave: () => Approve(second, 3));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Approve(first, 2));

        using var check = NewContext();
        Assert.Equal(ReservationStatus.Approved, check.Reservations.Single(x => x.Id == 3).Status);
    }

    [Fact]
    public async Task Create_DoubleClick_OnlyOneReservationIsSaved()
    {
        using var second = NewContext();
        using var first = NewContext(beforeSave: () => Create(second));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Create(first));
    }

    [Fact]
    public async Task Approve_WhileTheCustomerCancels_TheCancellationStays()
    {
        // The customer cancels reservation 2 while the admin is approving it.
        using var second = NewContext();
        using var first = NewContext(beforeSave: () => Cancel(second, 2));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Approve(first, 2));

        using var check = NewContext();
        Assert.Equal(ReservationStatus.Cancelled, check.Reservations.Single(x => x.Id == 2).Status);
    }

    [Fact]
    public async Task OneRequestAtATime_IsSavedNormally()
    {
        using var context = NewContext();

        await Refund(context, 30m);
        await Refund(context, 20m);

        using var check = NewContext();
        Assert.Equal(50m, check.Transactions.Where(x => x.Type == TransactionType.Refund).Sum(x => x.Amount));
        Assert.Equal(2, check.Invoices.Single().Version);
    }
}
