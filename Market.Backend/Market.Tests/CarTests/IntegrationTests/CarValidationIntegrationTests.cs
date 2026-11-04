using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Shared.Dtos;

namespace Market.Tests.CarTests.IntegrationTests;

// Runs the whole API on the in-memory database, including the seeded branch, manufacturer and model.
public class CarValidationIntegrationTests : IClassFixture<CarValidationIntegrationTests.ApiFactory>, IAsyncLifetime
{
    private const string CarsUrl = "api/sitdrive/cars";
    private const int SeededCarId = 5001;

    private readonly HttpClient _client;

    private readonly ApiFactory _factory;

    public CarValidationIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        var token = await LoginAsync(_client, "admin@sitdrive.ba", "Admin123!");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }

    private sealed record LoginResponse(string AccessToken);

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("IntegrationTests");
        }
    }

    private static object CreateBody(string licensePlate, string vin, decimal dailyPrice = 85.50m) => new
    {
        firmId = 1001,
        manufacturerId = 3001,
        branchId = 2001,
        carModelId = 4001,
        licensePlate,
        vin,
        color = "Black",
        transmission = 0,
        year = 2024,
        powerKw = 80,
        fuelConsumption = 0,
        dailyPrice,
        status = 0
    };

    [Fact]
    public async Task Post_WithoutToken_ReturnsUnauthorized()
    {
        var anonymous = _factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync(CarsUrl, CreateBody("X-ANON-1", "VIN-ANON-1"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_AsCustomer_ReturnsForbidden()
    {
        var customer = _factory.CreateClient();
        var token = await LoginAsync(customer, "customer@sitdrive.ba", "Customer123!");
        customer.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await customer.PostAsJsonAsync(CarsUrl, CreateBody("X-CUST-1", "VIN-CUST-1"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_WithoutToken_ReturnsOk()
    {
        var anonymous = _factory.CreateClient();

        var response = await anonymous.GetAsync($"{CarsUrl}?page=1&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidCar_ReturnsBadRequestWithValidationError()
    {
        var response = await _client.PostAsJsonAsync(CarsUrl, CreateBody("   ", "VIN-INVALID", dailyPrice: 85.555m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("validation.error", error!.Code);
        Assert.Contains("License plate is required.", error.Message);
        Assert.Contains("Daily price can have at most 2 decimal places.", error.Message);
    }

    [Fact]
    public async Task Post_ValidCar_ReturnsCreated()
    {
        var response = await _client.PostAsJsonAsync(CarsUrl, CreateBody("X-VALID-1", "VIN-VALID-1"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Patch_InvalidField_ReturnsBadRequest()
    {
        var response = await _client.PatchAsJsonAsync($"{CarsUrl}/{SeededCarId}", new { dailyPrice = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ValidFieldOnMissingCar_StillReturnsNotFound()
    {
        var response = await _client.PatchAsJsonAsync($"{CarsUrl}/999999", new { dailyPrice = 10 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
