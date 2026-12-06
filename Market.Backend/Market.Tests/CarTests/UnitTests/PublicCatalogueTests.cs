using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

/// <summary>The car endpoints are public, so the backend itself hides cars that are not offered and the VIN.</summary>
public class PublicCatalogueTests
{
    private const int ActiveCarId = 1;
    private const int InactiveCarId = 2;

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Branches.Add(new Branch { Id = 1, Name = "Sarajevo", Address = "A", Email = "b@test.ba", PhoneNumber = "1" });
        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "Volkswagen" });
        context.CarModels.Add(new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" });
        context.Cars.AddRange(
            Car(ActiveCarId, "SA-1", EntityStatus.Active),
            Car(InactiveCarId, "SA-2", EntityStatus.Inactive));
        context.SaveChanges();
        return context;
    }

    private static Car Car(int id, string plate, EntityStatus status) => new()
    {
        Id = id, BranchId = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = plate, Vin = "VIN-" + id,
        Color = "Crna", DailyPrice = 80m, Year = 2020, Status = status
    };

    private static Task<PageResult<CarListItemDto>> List(DatabaseContext context, TestUser user, EntityStatus? status = null) =>
        new GetCarsQueryHandler(context, user, TimeProvider.System).Handle(
            new GetCarsQuery(new PageRequest(), null, null, null, null, null, null, null, Status: status),
            CancellationToken.None);

    [Fact]
    public async Task Guest_GetsOnlyActiveCars_EvenWhenAskingForInactive()
    {
        using var context = GetInMemoryDbContext();

        var all = await List(context, TestUser.Guest);
        var inactive = await List(context, TestUser.Guest, EntityStatus.Inactive);

        Assert.Equal(ActiveCarId, Assert.Single(all.Items).Id);
        Assert.Equal(ActiveCarId, Assert.Single(inactive.Items).Id);
    }

    [Fact]
    public async Task Admin_GetsAllCars_AndCanFilterByStatus()
    {
        using var context = GetInMemoryDbContext();

        var all = await List(context, TestUser.Admin);
        var inactive = await List(context, TestUser.Admin, EntityStatus.Inactive);

        Assert.Equal(2, all.Items.Count);
        Assert.Equal(InactiveCarId, Assert.Single(inactive.Items).Id);
    }

    [Fact]
    public async Task Guest_Details_HideVin_AndInactiveCar()
    {
        using var context = GetInMemoryDbContext();
        var handler = new GetCarByIdQueryHandler(context, TestUser.Guest);

        var details = await handler.Handle(new GetCarByIdQuery(ActiveCarId), CancellationToken.None);

        Assert.Null(details.Vin);
        await Assert.ThrowsAsync<MarketNotFoundException>(
            () => handler.Handle(new GetCarByIdQuery(InactiveCarId), CancellationToken.None));
    }

    [Fact]
    public async Task Admin_Details_ShowVin_AndInactiveCar()
    {
        using var context = GetInMemoryDbContext();

        var details = await new GetCarByIdQueryHandler(context, TestUser.Admin)
            .Handle(new GetCarByIdQuery(InactiveCarId), CancellationToken.None);

        Assert.Equal("VIN-2", details.Vin);
    }
}
