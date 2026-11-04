using System.Net;
using System.Net.Http.Json;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;

namespace Market.Tests.CarTests.IntegrationTests;

// Uses the cars seeded by StaticDataSeeder. Those cars have no reservations.
[Collection(CarApiCollection.Name)]
public class CarCatalogueIntegrationTests
{
    private const string CarsUrl = "api/sitdrive/cars";
    private const int SeededCarId = 5001;
    private const int MissingCarId = 999999;

    private static readonly string From = DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd");
    private static readonly string To = DateTime.UtcNow.AddDays(12).ToString("yyyy-MM-dd");

    private readonly HttpClient _client;

    public CarCatalogueIntegrationTests(CarApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCars_WithStatusAndDates_ReturnsFreeSeededCars()
    {
        var result = await _client.GetFromJsonAsync<PageResult<CarListItemDto>>(
            $"{CarsUrl}?status=0&availableFrom={From}&availableTo={To}&pageSize=50");

        Assert.Contains(result!.Items, x => x.Id == SeededCarId);
    }

    [Fact]
    public async Task GetCars_OnlyOneDate_ReturnsBadRequest()
    {
        var response = await _client.GetAsync($"{CarsUrl}?availableFrom={From}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAvailability_FreeCar_ReturnsAvailable()
    {
        var result = await _client.GetFromJsonAsync<CarAvailabilityDto>(
            $"{CarsUrl}/{SeededCarId}/availability?from={From}&to={To}");

        Assert.True(result!.IsAvailable);
    }

    [Fact]
    public async Task GetAvailability_MissingCar_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"{CarsUrl}/{MissingCarId}/availability?from={From}&to={To}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAvailability_ReturnBeforePickup_ReturnsBadRequest()
    {
        var response = await _client.GetAsync($"{CarsUrl}/{SeededCarId}/availability?from={To}&to={From}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
