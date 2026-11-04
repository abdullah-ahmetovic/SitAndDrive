using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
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

    private sealed class FakeCurrentUser(int? userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => true;
    }

    private static DatabaseContext GetInMemoryDbContext(ReservationStatus status)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Employees.Add(new Employee { Id = EmployeeId, PersonId = AdminPersonId, NationalIdNumber = "1" });
        context.Reservations.Add(new Reservation { Id = 1, CarId = 1, CustomerId = 1, DaysCount = 3, Status = status });
        context.SaveChanges();

        return context;
    }

    private static Task Approve(DatabaseContext context, int id = 1, int? userId = AdminPersonId) =>
        new ApproveReservationCommandHandler(context, new FakeCurrentUser(userId), Clock)
            .Handle(new ApproveReservationCommand(id), CancellationToken.None);

    private static Task Reject(DatabaseContext context, int id = 1) =>
        new RejectReservationCommandHandler(context)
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
    }

    [Theory]
    [InlineData(ReservationStatus.Approved)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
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
}
