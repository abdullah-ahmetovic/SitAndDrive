using Market.Application.Common.Exceptions;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class GetCarAvailabilityTests
{
    private const int FirmId = 1001;
    private const int CarId = 10;
    private static readonly DateTime Pickup = new(2030, 6, 10);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.ApplicationSettings.Add(new ApplicationSettings { FirmId = FirmId, MinRentalDays = 1, MaxRentalDays = 30 });
        context.Cars.Add(new Car
        {
            Id = CarId, FirmId = FirmId, ManufacturerId = 1, CarModelId = 1,
            LicensePlate = "SA-123", Vin = "VIN-1", Color = "Black", DailyPrice = 85m, Status = EntityStatus.Active
        });
        context.SaveChanges();

        return context;
    }

    private static Task<CarAvailabilityDto?> Check(DatabaseContext context, int days) =>
        new GetCarAvailabilityQueryHandler(context, new FakeTimeProvider(new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero)))
            .Handle(new GetCarAvailabilityQuery(CarId, Pickup, Pickup.AddDays(days)), CancellationToken.None);

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task RentalLengthWithinSettings_IsChecked(int days)
    {
        using var context = GetInMemoryDbContext();

        var result = await Check(context, days);

        Assert.True(result!.IsAvailable);
    }

    [Fact]
    public async Task RentalLongerThanTheMaximum_IsRejectedLikeTheReservation()
    {
        using var context = GetInMemoryDbContext();

        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Check(context, 31));

        Assert.Equal("Najam mora trajati između 1 i 30 dana.", ex.Message);
    }

    [Fact]
    public async Task CarSearch_RentalLongerThanTheMaximum_IsRejectedLikeTheReservation()
    {
        using var context = GetInMemoryDbContext();
        var handler = new GetCarsQueryHandler(context, TestUser.Guest,
            new FakeTimeProvider(new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero)));

        Task Search(int days) => handler.Handle(
            new GetCarsQuery(new PageRequest(), null, null, null, null, null, null, null,
                AvailableFrom: Pickup, AvailableTo: Pickup.AddDays(days)),
            CancellationToken.None);

        await Search(30);
        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Search(31));

        Assert.Equal("reservation.rental_length", ex.Code);
    }
}
