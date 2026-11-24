using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Tests.CarTests.IntegrationTests;

namespace Market.Tests.ReservationTests.IntegrationTests;

// Logs in with the users created by DynamicDataSeeder and reserves seeded cars far in the future.
[Collection(CarApiCollection.Name)]
public class CreateReservationIntegrationTests
{
    private const string ReservationsUrl = "api/sitdrive/reservations";

    private readonly CarApiFactory _factory;

    public CreateReservationIntegrationTests(CarApiFactory factory)
    {
        _factory = factory;
    }

    private sealed record LoginResult(string AccessToken);

    private async Task<HttpClient> LoggedInClient(string email, string password)
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("api/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();

        var result = await login.Content.ReadFromJsonAsync<LoginResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        return client;
    }

    private static object Body(int carId, string pickup, string returnDate) =>
        new { carId, pickupDate = pickup, returnDate };

    [Fact]
    public async Task Post_Customer_CreatesReservationAndBlocksTheDates()
    {
        var client = await LoggedInClient("customer@sitdrive.ba", "Customer123!");

        var first = await client.PostAsJsonAsync(ReservationsUrl, Body(5002, "2035-03-10", "2035-03-15"));
        var second = await client.PostAsJsonAsync(ReservationsUrl, Body(5002, "2035-03-12", "2035-03-20"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidDates_ReturnsBadRequest()
    {
        var client = await LoggedInClient("customer@sitdrive.ba", "Customer123!");

        var response = await client.PostAsJsonAsync(ReservationsUrl, Body(5003, "2035-03-15", "2035-03-10"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_Anonymous_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(ReservationsUrl, Body(5003, "2035-03-10", "2035-03-15"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_Admin_ReturnsForbidden()
    {
        var client = await LoggedInClient("admin@sitdrive.ba", "Admin123!");

        var response = await client.PostAsJsonAsync(ReservationsUrl, Body(5003, "2035-03-10", "2035-03-15"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
