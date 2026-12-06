using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;
using Market.Application.Modules.SitDrive.Cars.Commands.DeleteCar;
using Market.Application.Modules.SitDrive.Cars.Commands.UpdateCar;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class CarCommandHandlerTests
{
    private const int FirmId = 1001;
    private const int BranchId = 1;
    private const int CarId = 10;
    private const int DeletedCarId = 11;

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Branches.Add(new Branch { Id = BranchId, FirmId = FirmId, Name = "Sarajevo", Address = "A", Email = "b@test.ba", PhoneNumber = "1" });
        context.Manufacturers.Add(new Manufacturer { Id = 1, FirmId = FirmId, Name = "Volkswagen" });
        context.CarModels.Add(new CarModel { Id = 1, FirmId = FirmId, ManufacturerId = 1, Name = "Golf" });
        context.Cars.AddRange(
            Car(CarId, "SA-123", "VIN-1"),
            Car(DeletedCarId, "SA-999", "VIN-9", isDeleted: true));
        context.SaveChanges();

        return context;
    }

    private static Car Car(int id, string plate, string vin, bool isDeleted = false) => new()
    {
        Id = id,
        FirmId = FirmId,
        BranchId = BranchId,
        ManufacturerId = 1,
        CarModelId = 1,
        LicensePlate = plate,
        Vin = vin,
        Color = "Black",
        Year = 2020,
        PowerKw = 81,
        DailyPrice = 85m,
        Status = EntityStatus.Active,
        IsDeleted = isDeleted
    };

    private static CreateCarCommand Create(string plate, string vin) => new(new CreateCarRequestDto
    {
        BranchId = BranchId,
        ManufacturerId = 1,
        CarModelId = 1,
        LicensePlate = plate,
        Vin = vin,
        Color = "White",
        Year = 2022,
        PowerKw = 100,
        DailyPrice = 90m
    });

    private static UpdateCarCommand Update(string plate, string vin) => new(CarId, new UpdateCarRequestDto
    {
        BranchId = BranchId,
        ManufacturerId = 1,
        CarModelId = 1,
        LicensePlate = plate,
        Vin = vin,
        Color = "Black",
        Year = 2020,
        PowerKw = 81,
        DailyPrice = 85m,
        Status = EntityStatus.Active
    });

    [Fact]
    public async Task Create_TakesTheFirmFromTheBranch()
    {
        using var context = GetInMemoryDbContext();

        var id = await new CreateCarCommandHandler(context).Handle(Create(" SA-500 ", "VIN-5"), CancellationToken.None);

        var car = await context.Cars.SingleAsync(x => x.Id == id);
        Assert.Equal(FirmId, car.FirmId);
        Assert.Equal("SA-500", car.LicensePlate);
    }

    [Theory]
    [InlineData(" SA-123", "VIN-NEW")]  // same plate with a leading space
    [InlineData("SA-999", "VIN-NEW")]   // plate of a deleted car
    [InlineData("SA-NEW", " VIN-1 ")]   // same VIN with spaces
    [InlineData("SA-NEW", "VIN-9")]     // VIN of a deleted car
    public async Task Create_DuplicatePlateOrVin_IsRejectedWithAMessage(string plate, string vin)
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new CreateCarCommandHandler(context).Handle(Create(plate, vin), CancellationToken.None));
    }

    [Theory]
    [InlineData(" SA-999", "VIN-1")]  // plate of a deleted car
    [InlineData("SA-123", "VIN-9 ")]  // VIN of a deleted car
    public async Task Update_DuplicateOfADeletedCar_IsRejectedWithAMessage(string plate, string vin)
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new UpdateCarCommandHandler(context).Handle(Update(plate, vin), CancellationToken.None));
    }

    [Fact]
    public async Task Update_OwnPlateWithSpaces_IsSavedTrimmed()
    {
        using var context = GetInMemoryDbContext();

        await new UpdateCarCommandHandler(context).Handle(Update(" SA-123 ", "VIN-1"), CancellationToken.None);

        Assert.Equal("SA-123", (await context.Cars.SingleAsync(x => x.Id == CarId)).LicensePlate);
    }

    [Theory]
    [InlineData(ReservationStatus.Pending)]
    [InlineData(ReservationStatus.Approved)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)] // its invoice and payments are reached through the car
    public async Task Delete_CarWithAnyReservation_IsRejected(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Add(new Reservation { Id = 1, FirmId = FirmId, CarId = CarId, CustomerId = 1, DaysCount = 3, Status = status });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear(); // a request starts with an empty context

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new DeleteCarCommandHandler(context).Handle(new DeleteCarCommand(CarId), CancellationToken.None));

        Assert.False((await context.Cars.SingleAsync(x => x.Id == CarId)).IsDeleted);
    }

    [Fact]
    public async Task Delete_CarThatWasNeverReserved_IsDeleted()
    {
        using var context = GetInMemoryDbContext();

        await new DeleteCarCommandHandler(context).Handle(new DeleteCarCommand(CarId), CancellationToken.None);

        Assert.False(await context.Cars.AnyAsync(x => x.Id == CarId));
    }

    [Theory]
    [InlineData(ReservationStatus.Approved, false)]
    [InlineData(ReservationStatus.Completed, false)] // its invoice was issued for this car
    [InlineData(ReservationStatus.Cancelled, true)]  // never driven, so it does not lock the car
    public async Task Update_VinOfACarWithReservations_IsLocked(ReservationStatus status, bool allowed)
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Add(new Reservation { Id = 1, FirmId = FirmId, CarId = CarId, CustomerId = 1, DaysCount = 3, Status = status });
        await context.SaveChangesAsync();

        var update = () => new UpdateCarCommandHandler(context).Handle(Update("SA-123", "VIN-NEW"), CancellationToken.None);

        if (allowed)
            await update();
        else
            await Assert.ThrowsAsync<MarketBusinessRuleException>(update);
        Assert.Equal(allowed ? "VIN-NEW" : "VIN-1", (await context.Cars.AsNoTracking().SingleAsync(x => x.Id == CarId)).Vin);
    }

    [Fact]
    public async Task Update_PlateOfACarWithReservations_IsAllowed()
    {
        using var context = GetInMemoryDbContext();
        context.Reservations.Add(new Reservation { Id = 1, FirmId = FirmId, CarId = CarId, CustomerId = 1, DaysCount = 3, Status = ReservationStatus.Completed });
        await context.SaveChangesAsync();

        await new UpdateCarCommandHandler(context).Handle(Update("SA-777", "VIN-1"), CancellationToken.None);

        Assert.Equal("SA-777", (await context.Cars.SingleAsync(x => x.Id == CarId)).LicensePlate);
    }

    [Fact]
    public async Task Update_ModelOfAnotherManufacturer_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        context.Manufacturers.Add(new Manufacturer { Id = 2, FirmId = FirmId, Name = "BMW" });
        await context.SaveChangesAsync();
        var bmwGolf = new UpdateCarCommand(CarId, new UpdateCarRequestDto
        {
            BranchId = BranchId, ManufacturerId = 2, CarModelId = 1, LicensePlate = "SA-123", Vin = "VIN-1",
            Color = "Crna", Year = 2020, PowerKw = 81, DailyPrice = 85m, Status = EntityStatus.Active
        });

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new UpdateCarCommandHandler(context).Handle(bmwGolf, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateOrDelete_UnknownCar_IsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new UpdateCarCommandHandler(context).Handle(Update("SA-1", "V-1") with { Id = 999 }, CancellationToken.None));
        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new DeleteCarCommandHandler(context).Handle(new DeleteCarCommand(999), CancellationToken.None));
    }
}
