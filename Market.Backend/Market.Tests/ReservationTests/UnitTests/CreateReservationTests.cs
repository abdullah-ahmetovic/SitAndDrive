using FluentValidation.TestHelper;
using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class CreateReservationTests
{
    private const int FirmId = 7;
    private const int PersonId = 10;
    private const int CustomerId = 20;
    private const int CarId = 1;
    private const int InactiveCarId = 2;

    private static readonly DateTimeOffset Now = new(2030, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly FakeTimeProvider Clock = new(Now);

    private sealed class FakeCurrentUser(int? userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => false;
    }

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Customers.Add(new Customer { Id = CustomerId, PersonId = PersonId, FirmId = FirmId, DriverLicenseNumber = "DL-1" });
        context.Cars.AddRange(NewCar(CarId, EntityStatus.Active), NewCar(InactiveCarId, EntityStatus.Inactive));
        context.ApplicationSettings.Add(new ApplicationSettings { FirmId = FirmId, MinRentalDays = 2, MaxRentalDays = 10 });
        context.SaveChanges();

        return context;
    }

    private static Car NewCar(int id, EntityStatus status) => new()
    {
        Id = id,
        FirmId = FirmId,
        LicensePlate = $"PLATE-{id}",
        Vin = $"VIN-{id}",
        Color = "Black",
        DailyPrice = 85m,
        Status = status
    };

    private static Task<int> Create(DatabaseContext context, int carId, int fromDay, int toDay, int? userId = PersonId)
    {
        var handler = new CreateReservationCommandHandler(context, new FakeCurrentUser(userId), Clock);
        var command = new CreateReservationCommand(carId, new DateTime(2030, 6, fromDay), new DateTime(2030, 6, toDay));

        return handler.Handle(command, CancellationToken.None);
    }

    [Fact]
    public async Task Handle_FreeCar_CreatesPendingReservation()
    {
        using var context = GetInMemoryDbContext();

        var id = await Create(context, CarId, 10, 15);

        var reservation = await context.Reservations.SingleAsync(x => x.Id == id);
        Assert.Equal(CarId, reservation.CarId);
        Assert.Equal(CustomerId, reservation.CustomerId);
        Assert.Equal(FirmId, reservation.FirmId);
        Assert.Equal(new DateTime(2030, 6, 10), reservation.PlannedPickupDate);
        Assert.Equal(5, reservation.DaysCount);
        Assert.Equal(85m, reservation.DailyPrice); // the car's price is kept on the reservation
        Assert.Equal(Now.UtcDateTime, reservation.ReservationDate);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Theory]
    [InlineData(10, 11)] // one day, below the minimum of two
    [InlineData(10, 21)] // eleven days, above the maximum of ten
    public async Task Handle_LengthOutsideSettings_ThrowsBusinessRule(int fromDay, int toDay)
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Create(context, CarId, fromDay, toDay));

        Assert.Equal(0, await context.Reservations.CountAsync());
    }

    [Theory]
    [InlineData(10, 12)] // exactly the minimum
    [InlineData(10, 20)] // exactly the maximum
    public async Task Handle_LengthAtSettingsLimit_IsAllowed(int fromDay, int toDay)
    {
        using var context = GetInMemoryDbContext();

        await Create(context, CarId, fromDay, toDay);

        Assert.Equal(1, await context.Reservations.CountAsync());
    }

    [Fact]
    public async Task Handle_OverlappingDates_ThrowsConflictAndAddsNothing()
    {
        using var context = GetInMemoryDbContext();
        await Create(context, CarId, 10, 15);

        await Assert.ThrowsAsync<MarketConflictException>(() => Create(context, CarId, 12, 20));

        Assert.Equal(1, await context.Reservations.CountAsync());
    }

    [Fact]
    public async Task Handle_StartsOnReturnDayOfAnotherReservation_IsAllowed()
    {
        using var context = GetInMemoryDbContext();
        await Create(context, CarId, 10, 15);

        await Create(context, CarId, 15, 18);

        Assert.Equal(2, await context.Reservations.CountAsync());
    }

    [Fact]
    public async Task Handle_InactiveCar_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketConflictException>(() => Create(context, InactiveCarId, 10, 15));
    }

    [Fact]
    public async Task Handle_MissingCar_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Create(context, 999, 10, 15));
    }

    [Fact]
    public async Task Handle_UserWithoutCustomerProfile_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Create(context, CarId, 10, 15, userId: 999));
    }

    [Theory]
    [InlineData(2, 3, true)]   // today is 1 June, so the earliest pickup is 2 June
    [InlineData(5, 6, true)]
    [InlineData(5, 5, false)]  // same day
    [InlineData(6, 5, false)]  // return before pickup
    public void Validator_ReturnDate_IsChecked(int fromDay, int toDay, bool isValid)
    {
        var validator = new CreateReservationCommandValidator(Clock);

        var result = validator.TestValidate(
            new CreateReservationCommand(CarId, new DateTime(2030, 6, fromDay), new DateTime(2030, 6, toDay)));

        Assert.Equal(isValid, !result.Errors.Any());
    }

    [Fact]
    public void Validator_PastPickupAndInvalidCar_HaveErrors()
    {
        var validator = new CreateReservationCommandValidator(Clock);

        var result = validator.TestValidate(
            new CreateReservationCommand(0, new DateTime(2030, 5, 31), new DateTime(2030, 6, 3)));

        result.ShouldHaveValidationErrorFor(x => x.CarId);
        result.ShouldHaveValidationErrorFor(x => x.PickupDate);
    }

    [Fact]
    public async Task Handle_CustomerAlreadyHasAReservationForThoseDays_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        context.Cars.Add(new Car { Id = 99, FirmId = FirmId, LicensePlate = "P-99", Vin = "V-99", Color = "Bijela", DailyPrice = 70m, Status = EntityStatus.Active });
        await context.SaveChangesAsync();
        await Create(context, CarId, 10, 15);

        // another car, overlapping days
        await Assert.ThrowsAsync<MarketConflictException>(() => Create(context, 99, 12, 14));
        // another car, starting on the return day: allowed
        await Create(context, 99, 15, 17);

        Assert.Equal(2, await context.Reservations.CountAsync());
    }

    [Fact]
    public void Validator_PickupToday_IsRejected()
    {
        var validator = new CreateReservationCommandValidator(Clock);

        var result = validator.TestValidate(
            new CreateReservationCommand(CarId, new DateTime(2030, 6, 1), new DateTime(2030, 6, 3)));

        result.ShouldHaveValidationErrorFor(x => x.PickupDate).WithErrorMessage("Preuzimanje je moguće najranije sutra.");
    }

    [Fact]
    public void Validator_CountsTodayInBosnianTime()
    {
        // 23:30 UTC on 1 June is 01:30 on 2 June in BiH (summer time, UTC+2),
        // so today is already 2 June and the earliest pickup is 3 June.
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 1, 23, 30, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(BosniaTimeProvider.Zone);
        var validator = new CreateReservationCommandValidator(clock);

        var secondJune = validator.Validate(new CreateReservationCommand(CarId, new DateTime(2030, 6, 2), new DateTime(2030, 6, 4)));
        var thirdJune = validator.Validate(new CreateReservationCommand(CarId, new DateTime(2030, 6, 3), new DateTime(2030, 6, 5)));

        Assert.False(secondJune.IsValid);
        Assert.True(thirdJune.IsValid);
    }

    [Fact]
    public void Validator_PickupMoreThanAYearAhead_IsRejected()
    {
        var validator = new CreateReservationCommandValidator(Clock);
        var today = Now.UtcDateTime.Date;

        var tooFar = validator.Validate(new CreateReservationCommand(CarId, today.AddDays(366), today.AddDays(368)));
        var lastDay = validator.Validate(new CreateReservationCommand(CarId, today.AddDays(365), today.AddDays(367)));

        Assert.False(tooFar.IsValid);
        Assert.True(lastDay.IsValid);
    }
}
