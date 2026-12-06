using FluentValidation.TestHelper;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class SortingTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Branches.Add(new Branch { Id = 1, Name = "Sarajevo", Address = "A", Email = "b@test.ba", PhoneNumber = "1" });
        context.Manufacturers.AddRange(new Manufacturer { Id = 1, Name = "Volkswagen" }, new Manufacturer { Id = 2, Name = "Audi" });
        context.CarModels.AddRange(
            new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" },
            new CarModel { Id = 2, ManufacturerId = 2, Name = "A4" });
        context.Cars.AddRange(
            Car(1, "SA-1", manufacturerId: 1, modelId: 1, price: 85m, year: 2018),
            Car(2, "SA-2", manufacturerId: 2, modelId: 2, price: 105m, year: 2019),
            Car(3, "SA-3", manufacturerId: 1, modelId: 1, price: 70m, year: 2021));
        context.SaveChanges();

        return context;
    }

    private static Car Car(int id, string plate, int manufacturerId, int modelId, decimal price, int year) => new()
    {
        Id = id, BranchId = 1, ManufacturerId = manufacturerId, CarModelId = modelId,
        LicensePlate = plate, Vin = "VIN-" + id, Color = "Crna", DailyPrice = price, Year = year, Status = EntityStatus.Active
    };

    private static async Task<int[]> Ids(DatabaseContext context, string? sortBy, bool descending)
    {
        var result = await new GetCarsQueryHandler(context, TestUser.Guest, TimeProvider.System).Handle(
            new GetCarsQuery(new PageRequest { Page = 1, PageSize = 10 }, null, null, null, null, null, null, null,
                SortBy: sortBy, SortDescending: descending),
            CancellationToken.None);

        return result.Items.Select(x => x.Id).ToArray();
    }

    [Fact]
    public async Task NoColumn_NewestCarsFirst()
    {
        using var context = GetInMemoryDbContext();

        Assert.Equal([3, 2, 1], await Ids(context, null, false));
    }

    [Theory]
    [InlineData("pricePerDay", false, new[] { 3, 1, 2 })]
    [InlineData("pricePerDay", true, new[] { 2, 1, 3 })]
    [InlineData("year", false, new[] { 1, 2, 3 })]
    [InlineData("manufacturer", false, new[] { 2, 1, 3 })] // Audi first; the two VWs keep the Id order
    public async Task SortsByTheClickedColumn(string column, bool descending, int[] expected)
    {
        using var context = GetInMemoryDbContext();

        Assert.Equal(expected, await Ids(context, column, descending));
    }

    [Fact]
    public void UnknownColumn_IsRejectedByTheValidators()
    {
        var cars = new GetCarsQueryValidator(TimeProvider.System).TestValidate(
            new GetCarsQuery(new PageRequest(), null, null, null, null, null, null, null, SortBy: "vin; drop table"));
        var reservations = new GetReservationsQueryValidator().TestValidate(
            new GetReservationsQuery(new PageRequest(), null, null, null, null, SortBy: "password"));

        cars.ShouldHaveValidationErrorFor(x => x.SortBy).WithErrorMessage("Kolona za sortiranje nije podržana.");
        reservations.ShouldHaveValidationErrorFor(x => x.SortBy);
    }

    [Theory]
    [InlineData("pickup")]
    [InlineData("return")]
    [InlineData("customer")]
    public void KnownReservationColumn_IsAccepted(string column)
    {
        var result = new GetReservationsQueryValidator().TestValidate(
            new GetReservationsQuery(new PageRequest(), null, null, null, null, SortBy: column));

        result.ShouldNotHaveValidationErrorFor(x => x.SortBy);
    }
}
