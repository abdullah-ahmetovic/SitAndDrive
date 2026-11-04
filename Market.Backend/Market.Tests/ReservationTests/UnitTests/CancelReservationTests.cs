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

    // Pickup is on 10 June and the advance is returned until 24 hours before it.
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

    private static Task Cancel(DatabaseContext context, DateTimeOffset now, int? userId = OwnerPersonId) =>
        new CancelReservationCommandHandler(context, new FakeCurrentUser(userId), new FakeTimeProvider(now))
            .Handle(new CancelReservationCommand(ReservationId), CancellationToken.None);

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
    [InlineData(48, true)]
    [InlineData(24, true)] // exactly at the deadline
    [InlineData(23, false)]
    [InlineData(1, false)]
    public async Task Cancel_DecidesIfTheAdvanceIsReturned(int hoursBeforePickup, bool expected)
    {
        using var context = GetInMemoryDbContext();

        await Cancel(context, Before(hoursBeforePickup));

        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(Before(hoursBeforePickup).UtcDateTime, reservation.CancelledAtUtc);
        Assert.Equal(expected, reservation.IsAdvanceRefundable);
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
        Assert.Null(reservation.IsAdvanceRefundable);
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

        var clock = new FakeTimeProvider(Before(48));
        var owner = await new GetMyReservationsQueryHandler(context, new FakeCurrentUser(OwnerPersonId), clock)
            .Handle(new GetMyReservationsQuery(new PageRequest()), CancellationToken.None);
        var other = await new GetMyReservationsQueryHandler(context, new FakeCurrentUser(OtherPersonId), clock)
            .Handle(new GetMyReservationsQuery(new PageRequest()), CancellationToken.None);

        Assert.Equal(ReservationId, Assert.Single(owner.Items).Id);
        Assert.Empty(other.Items);
    }

    [Theory]
    [InlineData(24, true)]
    [InlineData(23, false)]
    public async Task MyReservations_TellsIfCancellingNowReturnsTheAdvance(int hoursBeforePickup, bool expected)
    {
        using var context = GetInMemoryDbContext();
        var car = new Car { Id = 1, LicensePlate = "A", Vin = "B", Color = "C" };
        car.Manufacturer = new Manufacturer { Name = "VW" };
        car.CarModel = new CarModel { Name = "Golf" };
        context.Cars.Add(car);
        context.People.Add(NewPerson(OwnerPersonId));
        context.SaveChanges();

        var result = await new GetMyReservationsQueryHandler(
                context, new FakeCurrentUser(OwnerPersonId), new FakeTimeProvider(Before(hoursBeforePickup)))
            .Handle(new GetMyReservationsQuery(new PageRequest()), CancellationToken.None);

        Assert.Equal(expected, Assert.Single(result.Items).AdvanceRefundableIfCancelledNow);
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
