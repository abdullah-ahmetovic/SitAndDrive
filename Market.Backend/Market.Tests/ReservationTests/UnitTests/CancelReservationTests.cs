using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.CancelReservation;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class CancelReservationTests
{
    private const int OwnerPersonId = 10;
    private const int OtherPersonId = 11;
    private const int FirmId = 7;
    private const int ReservationId = 1;

    // Pickup is on 10 June and a cancellation counts as late from 24 hours before it.
    private static readonly DateTime Pickup = new(2030, 6, 10);

    private sealed class FakeCurrentUser(int? userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => false;
    }

    private static DatabaseContext GetInMemoryDbContext(ReservationStatus status = ReservationStatus.Pending)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.ApplicationSettings.Add(new ApplicationSettings { FirmId = FirmId, CancellationHoursBeforePickup = 24 });
        context.Customers.AddRange(
            new Customer { Id = 1, PersonId = OwnerPersonId, DriverLicenseNumber = "DL-1" },
            new Customer { Id = 2, PersonId = OtherPersonId, DriverLicenseNumber = "DL-2" });
        context.Reservations.Add(new Reservation
        {
            Id = ReservationId,
            FirmId = FirmId,
            CarId = 1,
            CustomerId = 1,
            PlannedPickupDate = Pickup,
            DaysCount = 3,
            Status = status
        });
        context.SaveChanges();

        return context;
    }

    private static Task Cancel(DatabaseContext context, DateTimeOffset now, int? userId = OwnerPersonId, TimeZoneInfo? zone = null)
    {
        var clock = new FakeTimeProvider(now);
        if (zone is not null)
            clock.SetLocalTimeZone(zone);

        return new CancelReservationCommandHandler(context, new FakeCurrentUser(userId), clock)
            .Handle(new CancelReservationCommand(ReservationId), CancellationToken.None);
    }

    private static DateTimeOffset Before(int hours) =>
        new DateTimeOffset(Pickup, TimeSpan.Zero).AddHours(-hours);

    [Theory]
    [InlineData(ReservationStatus.Pending)]
    [InlineData(ReservationStatus.Approved)]
    public async Task Cancel_BeforeTheDeadline_CancelsReservation(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);

        await Cancel(context, Before(48));

        Assert.Equal(ReservationStatus.Cancelled, (await context.Reservations.SingleAsync()).Status);
    }

    [Theory]
    [InlineData(48, false)]
    [InlineData(24, false)] // exactly at the deadline
    [InlineData(23, true)]
    [InlineData(1, true)]
    public async Task Cancel_MarksLateCancellation(int hoursBeforePickup, bool expected)
    {
        using var context = GetInMemoryDbContext();

        await Cancel(context, Before(hoursBeforePickup));

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(Before(hoursBeforePickup).UtcDateTime, reservation.CancelledAtUtc);
        Assert.Equal(expected, reservation.IsLateCancellation);
    }

    [Theory]
    [InlineData(0)]   // at pickup
    [InlineData(-5)]  // after pickup
    public async Task Cancel_FromPickupOnwards_ThrowsBusinessRule(int hoursBeforePickup)
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Cancel(context, Before(hoursBeforePickup)));

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Null(reservation.CancelledAtUtc);
        Assert.False(reservation.IsLateCancellation);
    }

    [Fact]
    public async Task Cancel_PickupDayStartsAtMidnightInBosnia()
    {
        using var context = GetInMemoryDbContext();

        // 23:30 UTC on 9 June is 01:30 on 10 June in BiH (summer time, UTC+2): the pickup day has started.
        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            Cancel(context, new DateTimeOffset(2030, 6, 9, 23, 30, 0, TimeSpan.Zero), zone: BosniaTimeProvider.Zone));

        Assert.Equal(ReservationStatus.Pending, (await context.Reservations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Cancel_LateDeadlineIsCountedInBosnianTime()
    {
        using var context = GetInMemoryDbContext();

        // 22:30 UTC on 8 June is 00:30 on 9 June in BiH: less than 24 hours before the pickup day, so it is late.
        var now = new DateTimeOffset(2030, 6, 8, 22, 30, 0, TimeSpan.Zero);
        await Cancel(context, now, zone: BosniaTimeProvider.Zone);

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.True(reservation.IsLateCancellation);
        Assert.Equal(now.UtcDateTime, reservation.CancelledAtUtc); // the moment is still saved in UTC
    }

    [Theory]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    public async Task Cancel_ClosedReservation_ThrowsConflict(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);

        await Assert.ThrowsAsync<MarketConflictException>(() => Cancel(context, Before(48)));
    }

    [Fact]
    public async Task Cancel_ReservationOfAnotherCustomer_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Cancel(context, Before(48), OtherPersonId));

        Assert.Equal(ReservationStatus.Pending, (await context.Reservations.SingleAsync()).Status);
    }

    [Fact]
    public async Task MyReservations_ListsOnlyTheOwnersReservations()
    {
        using var context = GetInMemoryDbContext();
        var car = new Car { Id = 1, LicensePlate = "A", Vin = "B", Color = "C" };
        car.Manufacturer = new Manufacturer { Name = "VW" };
        car.CarModel = new CarModel { Name = "Golf" };
        context.Cars.Add(car);
        context.People.AddRange(NewPerson(OwnerPersonId), NewPerson(OtherPersonId));
        context.SaveChanges();

        var owner = await new GetMyReservationsQueryHandler(context, new FakeCurrentUser(OwnerPersonId))
            .Handle(new GetMyReservationsQuery(new PageRequest()), CancellationToken.None);
        var other = await new GetMyReservationsQueryHandler(context, new FakeCurrentUser(OtherPersonId))
            .Handle(new GetMyReservationsQuery(new PageRequest()), CancellationToken.None);

        Assert.Equal(ReservationId, Assert.Single(owner.Items).Id);
        Assert.Empty(other.Items);
    }

    private static Person NewPerson(int id) => new()
    {
        Id = id,
        FirstName = "Test",
        LastName = "Person",
        Email = $"person{id}@test.ba",
        PasswordHash = "x",
        PhoneNumber = "1"
    };
}
