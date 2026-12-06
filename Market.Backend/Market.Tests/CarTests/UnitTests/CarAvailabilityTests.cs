using Market.Application.Common.Exceptions;
using FluentValidation.TestHelper;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Cars.Queries;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class CarAvailabilityTests
{
    private const int CarId = 1;
    private const int InactiveCarId = 2;

    // The existing reservation covers 10 to 15 June (five days).
    private static readonly DateTime Pickup = new(2030, 6, 10);

    // "Today" for the checks: before the reservation starts.
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Cars.AddRange(NewCar(CarId, EntityStatus.Active), NewCar(InactiveCarId, EntityStatus.Inactive));
        context.Reservations.Add(new Reservation
        {
            CarId = CarId,
            CustomerId = 1,
            PlannedPickupDate = Pickup,
            DaysCount = 5
        });
        context.SaveChanges();

        return context;
    }

    private static Car NewCar(int id, EntityStatus status) => new()
    {
        Id = id,
        LicensePlate = $"PLATE-{id}",
        Vin = $"VIN-{id}",
        Color = "Black",
        Status = status
    };

    private static async Task<bool> IsAvailable(DatabaseContext context, int carId, DateTime from, DateTime to, TimeProvider? clock = null)
    {
        var handler = new GetCarAvailabilityQueryHandler(context, clock ?? Clock);
        var result = await handler.Handle(new GetCarAvailabilityQuery(carId, from, to), CancellationToken.None);

        return result!.IsAvailable;
    }

    [Theory]
    [InlineData(1, 5, true)]    // ends before the reservation
    [InlineData(5, 10, true)]   // returned on the pickup day of the reservation
    [InlineData(15, 20, true)]  // starts on the return day of the reservation
    [InlineData(8, 12, false)]  // overlaps the start
    [InlineData(12, 20, false)] // overlaps the end
    [InlineData(11, 13, false)] // inside the reservation
    [InlineData(5, 20, false)]  // covers the whole reservation
    public async Task Handle_ChecksOverlapWithReservation(int fromDay, int toDay, bool expected)
    {
        using var context = GetInMemoryDbContext();

        var result = await IsAvailable(context, CarId, new DateTime(2030, 6, fromDay), new DateTime(2030, 6, toDay));

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Handle_DeletedReservation_DoesNotBlockTheCar()
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Remove(context.Reservations.Single());
        context.SaveChanges();

        Assert.True(await IsAvailable(context, CarId, new DateTime(2030, 6, 11), new DateTime(2030, 6, 13)));
    }

    [Theory]
    [InlineData(ReservationStatus.Pending, false)]
    [InlineData(ReservationStatus.Approved, false)]
    [InlineData(ReservationStatus.Rejected, true)]
    [InlineData(ReservationStatus.Cancelled, true)]
    [InlineData(ReservationStatus.Completed, true)]
    [InlineData(ReservationStatus.NoShow, true)]
    public async Task Handle_ReservationStatus_DecidesIfTheCarIsHeld(ReservationStatus status, bool expected)
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Single().Status = status;
        context.SaveChanges();

        var result = await IsAvailable(context, CarId, new DateTime(2030, 6, 11), new DateTime(2030, 6, 13));

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Handle_InactiveCar_IsNotAvailable()
    {
        using var context = GetInMemoryDbContext();

        Assert.False(await IsAvailable(context, InactiveCarId, new DateTime(2030, 6, 1), new DateTime(2030, 6, 2)));
    }

    [Fact]
    public async Task Handle_MissingCar_IsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var handler = new GetCarAvailabilityQueryHandler(context, Clock);

        await Assert.ThrowsAsync<MarketNotFoundException>(() => handler.Handle(
            new GetCarAvailabilityQuery(999, new DateTime(2030, 6, 1), new DateTime(2030, 6, 2)),
            CancellationToken.None));
    }

    [Fact]
    public void Validator_PickupBeforeTomorrowOrReturnBeforePickup_HasErrors()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 10, 12, 0, 0, TimeSpan.Zero));
        var validator = new GetCarAvailabilityQueryValidator(clock);

        var valid = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 11), new DateTime(2030, 6, 12)));
        var today = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 10), new DateTime(2030, 6, 12)));
        var past = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 9), new DateTime(2030, 6, 11)));
        var sameDay = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 12), new DateTime(2030, 6, 12)));

        valid.ShouldNotHaveAnyValidationErrors();
        today.ShouldHaveValidationErrorFor(x => x.From);
        past.ShouldHaveValidationErrorFor(x => x.From);
        sameDay.ShouldHaveValidationErrorFor(x => x.To);
    }

    [Fact]
    public void ListValidator_DatesMustComeTogetherAndInOrder()
    {
        var validator = new GetCarsQueryValidator(Clock);
        var paging = new PageRequest();

        GetCarsQuery Query(DateTime? from, DateTime? to) =>
            new(paging, null, null, null, null, null, null, null, AvailableFrom: from, AvailableTo: to);

        validator.TestValidate(Query(null, null)).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(Query(Pickup, Pickup.AddDays(1))).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(Query(Pickup, null)).ShouldHaveValidationErrorFor(x => x.AvailableTo);
        validator.TestValidate(Query(null, Pickup)).ShouldHaveValidationErrorFor(x => x.AvailableFrom);
        validator.TestValidate(Query(Pickup, Pickup)).ShouldHaveValidationErrorFor(x => x.AvailableTo);
    }

    [Fact]
    public void ListValidator_UsesTheSamePickupRulesAsTheReservation()
    {
        // Today is 1 June 2030: the earliest pickup is 2 June, the latest 365 days ahead.
        var validator = new GetCarsQueryValidator(Clock);
        var paging = new PageRequest();
        var today = new DateTime(2030, 6, 1);

        GetCarsQuery Query(DateTime from) =>
            new(paging, null, null, null, null, null, null, null, AvailableFrom: from, AvailableTo: from.AddDays(2));

        validator.TestValidate(Query(today.AddDays(1))).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(Query(today.AddDays(365))).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(Query(today)).ShouldHaveValidationErrorFor(x => x.AvailableFrom);
        validator.TestValidate(Query(today.AddDays(366))).ShouldHaveValidationErrorFor(x => x.AvailableFrom);
    }

    [Fact]
    public void Validators_CountWholeDays_TheTimeOfTheDateDoesNotMatter()
    {
        var validator = new GetCarAvailabilityQueryValidator(Clock);

        // Pickup tomorrow evening, return the day after in the morning: still one whole day.
        var result = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 2, 18, 0, 0), new DateTime(2030, 6, 3, 9, 0, 0)));
        // Return later on the same day as the pickup: no whole day.
        var sameDay = validator.TestValidate(
            new GetCarAvailabilityQuery(CarId, new DateTime(2030, 6, 2, 8, 0, 0), new DateTime(2030, 6, 2, 20, 0, 0)));

        result.ShouldNotHaveAnyValidationErrors();
        sameDay.ShouldHaveValidationErrorFor(x => x.To);
    }

    [Theory]
    [InlineData(ReservationStatus.Approved, false)] // the car has not come back yet
    [InlineData(ReservationStatus.Completed, true)] // closed: the car is back
    [InlineData(ReservationStatus.NoShow, true)]    // never picked up
    public async Task Handle_ApprovedRentalPastItsReturnDay_StillHoldsTheCar(ReservationStatus status, bool expected)
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Single().Status = status;
        context.SaveChanges();

        // Today is 20 June, the rental (10 to 15 June) should have ended five days ago.
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 20, 12, 0, 0, TimeSpan.Zero));

        var result = await IsAvailable(context, CarId, new DateTime(2030, 6, 22), new DateTime(2030, 6, 25), clock);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Handle_ApprovedRentalEndingToday_DoesNotHoldTheCarAfterwards()
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Single().Status = ReservationStatus.Approved;
        context.SaveChanges();

        // The car is due back today, so it is not late yet.
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 15, 12, 0, 0, TimeSpan.Zero));

        Assert.True(await IsAvailable(context, CarId, new DateTime(2030, 6, 16), new DateTime(2030, 6, 18), clock));
    }

    [Fact]
    public async Task AvailableBetween_HidesBookedAndInactiveCars()
    {
        using var context = GetInMemoryDbContext();

        var booked = await context.Cars
            .AvailableBetween(new DateTime(2030, 6, 11), new DateTime(2030, 6, 13), Clock.GetUtcNow().Date)
            .ToListAsync();
        var free = await context.Cars
            .AvailableBetween(new DateTime(2030, 7, 1), new DateTime(2030, 7, 2), Clock.GetUtcNow().Date)
            .ToListAsync();

        Assert.Empty(booked);
        Assert.Equal(CarId, Assert.Single(free).Id);
    }
}
