using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;
using Market.Domain.SitDrive.Enums;
using Market.Tests.CarTests.IntegrationTests;

namespace Market.Tests.ReservationTests.IntegrationTests;

// Uses seeded car 5008 and dates that no other reservation test uses.
[Collection(CarApiCollection.Name)]
public class CancelReservationIntegrationTests
{
    private const string ReservationsUrl = "api/sitdrive/reservations";
    private const int CarId = 5008;

    private readonly CarApiFactory _factory;

    public CancelReservationIntegrationTests(CarApiFactory factory)
    {
        _factory = factory;
    }

    private sealed record LoginResult(string AccessToken);

    private async Task<HttpClient> Customer()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("api/auth/login", new
        {
            email = "customer@sitdrive.ba",
            password = "Customer123!"
        });
        login.EnsureSuccessStatusCode();

        var result = await login.Content.ReadFromJsonAsync<LoginResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        return client;
    }

    private static async Task<int> Reserve(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(ReservationsUrl, new
        {
            carId = CarId,
            pickupDate = TestDates.Day(200),
            returnDate = TestDates.Day(203)
        });
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<int>();
    }

    [Fact]
    public async Task Cancel_ShowsInMyListAndFreesTheDates()
    {
        var client = await Customer();
        var id = await Reserve(client);

        var cancel = await client.PostAsync($"{ReservationsUrl}/{id}/cancel", null);
        var cancelAgain = await client.PostAsync($"{ReservationsUrl}/{id}/cancel", null);
        var mine = await client.GetFromJsonAsync<PageResult<ReservationListItemDto>>($"{ReservationsUrl}/mine?pageSize=100");
        var reservedAgain = await Reserve(client);

        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, cancelAgain.StatusCode);
        var cancelled = Assert.Single(mine!.Items, x => x.Id == id);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAtUtc);
        Assert.False(cancelled.IsLateCancellation);
        Assert.NotEqual(id, reservedAgain);

        await client.PostAsync($"{ReservationsUrl}/{reservedAgain}/cancel", null);
    }

    [Fact]
    public async Task Anonymous_CannotCancelOrList()
    {
        var client = _factory.CreateClient();

        var cancel = await client.PostAsync($"{ReservationsUrl}/1/cancel", null);
        var mine = await client.GetAsync($"{ReservationsUrl}/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, mine.StatusCode);
    }
}
