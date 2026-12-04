using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;
using Market.Domain.SitDrive.Enums;
using Market.Tests.CarTests.IntegrationTests;

namespace Market.Tests.ReservationTests.IntegrationTests;

// Each test reserves its own seeded car in its own window of days, so the tests do not affect each other.
[Collection(CarApiCollection.Name)]
public class ReservationAdminIntegrationTests
{
    private const string ReservationsUrl = "api/sitdrive/reservations";

    private readonly CarApiFactory _factory;

    public ReservationAdminIntegrationTests(CarApiFactory factory)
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

    private Task<HttpClient> Admin() => LoggedInClient("admin@sitdrive.ba", "Admin123!");

    private Task<HttpClient> Customer() => LoggedInClient("customer@sitdrive.ba", "Customer123!");

    /// <summary>Car 5004 starts on day 250, car 5005 on day 255 and so on.</summary>
    private static int StartDay(int carId) => 230 + (carId - 5000) * 5;

    private async Task<int> CreateReservation(int carId)
    {
        var customer = await Customer();
        var response = await customer.PostAsJsonAsync(ReservationsUrl, new
        {
            carId,
            pickupDate = TestDates.Day(StartDay(carId)),
            returnDate = TestDates.Day(StartDay(carId) + 3)
        });
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<int>();
    }

    [Fact]
    public async Task Approve_ThenApproveAgain_ReturnsNoContentThenConflict()
    {
        var id = await CreateReservation(5004);
        var admin = await Admin();

        var first = await admin.PostAsync($"{ReservationsUrl}/{id}/approve", null);
        var second = await admin.PostAsync($"{ReservationsUrl}/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Reject_FreesTheCarForTheSameDates()
    {
        var id = await CreateReservation(5005);
        var admin = await Admin();

        var reject = await admin.PostAsync($"{ReservationsUrl}/{id}/reject", null);
        var again = await CreateReservation(5005);

        Assert.Equal(HttpStatusCode.NoContent, reject.StatusCode);
        Assert.NotEqual(id, again);
    }

    [Fact]
    public async Task GetReservations_FiltersByStatusAndPlate()
    {
        var id = await CreateReservation(5006);
        var admin = await Admin();

        var result = await admin.GetFromJsonAsync<PageResult<ReservationListItemDto>>(
            $"{ReservationsUrl}?status=0&search=M15-T-678");

        var item = Assert.Single(result!.Items, x => x.Id == id);
        Assert.Equal(ReservationStatus.Pending, item.Status);
        Assert.Equal(DateTime.UtcNow.Date.AddDays(StartDay(5006) + 3), item.ReturnDate);
        Assert.Equal("Test Customer", item.CustomerName);
    }

    [Fact]
    public async Task Customer_CannotListOrDecide()
    {
        var id = await CreateReservation(5007);
        var customer = await Customer();

        var list = await customer.GetAsync(ReservationsUrl);
        var approve = await customer.PostAsync($"{ReservationsUrl}/{id}/approve", null);

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
    }

    [Fact]
    public async Task Anonymous_CannotList()
    {
        var response = await _factory.CreateClient().GetAsync(ReservationsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
