using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.MarkNoShow;
using Market.Application.Modules.SitDrive.Reservations.Commands.RejectReservation;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class ReservationDecisionTests
{
    private const int AdminPersonId = 10;
    private const int EmployeeId = 30;

    private static readonly DateTimeOffset Now = new(2030, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly FakeTimeProvider Clock = new(Now);
    private static readonly DateTime Pickup = new(2030, 6, 10);

    private sealed class FakeCurrentUser(int? userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => true;
    }

    private static DatabaseContext GetInMemoryDbContext(ReservationStatus status, EntityStatus carStatus = EntityStatus.Active)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Employees.Add(new Employee { Id = EmployeeId, PersonId = AdminPersonId, NationalIdNumber = "1" });
        context.Cars.Add(new Car { Id = 1, LicensePlate = "A", Vin = "B", Color = "C", DailyPrice = 80m, Status = carStatus });
        context.Reservations.Add(new Reservation { Id = 1, CarId = 1, CustomerId = 1, PlannedPickupDate = Pickup, DaysCount = 3, Status = status });
        context.SaveChanges();

        return context;
    }

    private static Task Approve(DatabaseContext context, int id = 1, int? userId = AdminPersonId) =>
        new ApproveReservationCommandHandler(context, new FakeCurrentUser(userId), Clock)
            .Handle(new ApproveReservationCommand(id), CancellationToken.None);

    private static Task Reject(DatabaseContext context, int id = 1) =>
        new RejectReservationCommandHandler(context, new FakeCurrentUser(AdminPersonId), Clock)
            .Handle(new RejectReservationCommand(id), CancellationToken.None);

    [Fact]
    public async Task Approve_PendingReservation_SavesWhoApprovedItAndWhen()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);

        await Approve(context);

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Approved, reservation.Status);
        Assert.Equal(EmployeeId, reservation.ApprovedByEmployeeId);
        Assert.Equal(Now.UtcDateTime, reservation.ApprovedAtUtc);
    }

    [Fact]
    public async Task Reject_PendingReservation_ChangesStatus()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);

        await Reject(context);

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Rejected, reservation.Status);
        Assert.Null(reservation.ApprovedByEmployeeId);
        Assert.Equal(EmployeeId, reservation.RejectedByEmployeeId);
        Assert.Equal(Now.UtcDateTime, reservation.RejectedAtUtc);
    }

    [Theory]
    [InlineData(ReservationStatus.Approved)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.NoShow)]
    public async Task Decisions_OnNonPendingReservation_ThrowConflict(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);

        await Assert.ThrowsAsync<MarketConflictException>(() => Approve(context));
        await Assert.ThrowsAsync<MarketConflictException>(() => Reject(context));

        Assert.Equal(status, (await context.Reservations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Decisions_OnMissingReservation_ThrowNotFound()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Approve(context, id: 999));
        await Assert.ThrowsAsync<MarketNotFoundException>(() => Reject(context, id: 999));
    }

    [Fact]
    public async Task Approve_UserWithoutEmployeeProfile_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Approve(context, userId: 999));
    }

    [Fact]
    public async Task Approve_PickupDayAlreadyPassed_IsRejected()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 11, 8, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            new ApproveReservationCommandHandler(context, new FakeCurrentUser(AdminPersonId), clock)
                .Handle(new ApproveReservationCommand(1), CancellationToken.None));

        Assert.Equal(ReservationStatus.Pending, (await context.Reservations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Approve_CarNoLongerOffered_IsRejected()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending, EntityStatus.Inactive);

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Approve(context));
    }

    [Theory]
    [InlineData(8, 3, true)]   // 8th to 11th overlaps the 10th to 13th
    [InlineData(13, 2, false)] // starts on the return day of reservation 1: free
    [InlineData(7, 3, false)]  // returns on the pickup day of reservation 1: free
    public async Task Approve_OverlapWithAnotherApprovedReservation_IsRejected(int pickupDay, int days, bool overlaps)
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);
        context.Reservations.Add(new Reservation
        {
            Id = 2, CarId = 1, CustomerId = 2, PlannedPickupDate = new DateTime(2030, 6, pickupDay),
            DaysCount = days, Status = ReservationStatus.Approved
        });
        await context.SaveChangesAsync();

        if (overlaps)
            await Assert.ThrowsAsync<MarketConflictException>(() => Approve(context));
        else
            await Approve(context);
    }

    [Fact]
    public async Task Approve_EarlierRentalPastItsReturnDayNotClosed_IsRejectedWithAWarning()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Pending);
        // Picked up on 28 May for 3 days: the car should have come back on 31 May, and it is 5 June now.
        context.Reservations.Add(new Reservation
        {
            Id = 2, CarId = 1, CustomerId = 2, PlannedPickupDate = new DateTime(2030, 5, 28),
            DaysCount = 3, Status = ReservationStatus.Approved
        });
        await context.SaveChangesAsync();
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 5, 12, 0, 0, TimeSpan.Zero));

        var ex = await Assert.ThrowsAsync<MarketConflictException>(() =>
            new ApproveReservationCommandHandler(context, new FakeCurrentUser(AdminPersonId), clock)
                .Handle(new ApproveReservationCommand(1), CancellationToken.None));

        Assert.Contains("#2", ex.Message);
        Assert.Equal(ReservationStatus.Pending, (await context.Reservations.SingleAsync(x => x.Id == 1)).Status);
    }

    private static Task MarkNoShow(DatabaseContext context, TimeProvider clock, int id = 1) =>
        new MarkNoShowCommandHandler(context, clock).Handle(new MarkNoShowCommand(id), CancellationToken.None);

    [Theory]
    [InlineData(10)] // on the pickup day
    [InlineData(14)] // a few days later
    public async Task MarkNoShow_ApprovedReservationFromThePickupDay_IsClosedWithoutAnInvoice(int day)
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Approved);
        var now = new DateTimeOffset(2030, 6, day, 9, 0, 0, TimeSpan.Zero);

        await MarkNoShow(context, new FakeTimeProvider(now));

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.NoShow, reservation.Status);
        Assert.Equal(now.UtcDateTime, reservation.NoShowAtUtc);
        Assert.Null(reservation.ActualReturnDate);
        Assert.Empty(context.Invoices);
    }

    [Fact]
    public async Task MarkNoShow_BeforeThePickupDay_IsRejected()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Approved);

        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() => MarkNoShow(context, Clock));

        Assert.Equal("reservation.pickup_not_reached", ex.Code);
        Assert.Equal(ReservationStatus.Approved, (await context.Reservations.SingleAsync()).Status);
    }

    [Theory]
    [InlineData(ReservationStatus.Pending)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.NoShow)]
    public async Task MarkNoShow_NotApprovedReservation_ThrowsConflict(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);
        var onPickupDay = new FakeTimeProvider(new DateTimeOffset(2030, 6, 10, 9, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<MarketConflictException>(() => MarkNoShow(context, onPickupDay));
        await Assert.ThrowsAsync<MarketNotFoundException>(() => MarkNoShow(context, onPickupDay, id: 999));
    }
}
