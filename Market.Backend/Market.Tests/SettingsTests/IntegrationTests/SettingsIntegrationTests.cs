using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Tests.CarTests.IntegrationTests;

namespace Market.Tests.SettingsTests.IntegrationTests;

[Collection(CarApiCollection.Name)]
public class SettingsIntegrationTests
{
    private const string SettingsUrl = "api/sitdrive/settings";

    private readonly CarApiFactory _factory;

    public SettingsIntegrationTests(CarApiFactory factory)
    {
        _factory = factory;
    }

    private sealed record LoginResponse(string AccessToken);

    private async Task<HttpClient> ClientForAsync(string email, string password)
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("api/auth/login", new { email, password });
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }

    private static object Body(int minDays, int maxDays, decimal depositAmount = 200m) => new
    {
        companyName = "Sit & Drive d.o.o.",
        address = "Zmaja od Bosne 12, Sarajevo",
        email = "info@sitdrive.ba",
        phoneNumber = "+38761111222",
        minRentalDays = minDays,
        maxRentalDays = maxDays,
        cancellationHoursBeforePickup = 48,
        depositAmount
    };

    [Fact]
    public async Task Get_AsCustomer_ReturnsForbidden()
    {
        var client = await ClientForAsync("customer@sitdrive.ba", "Customer123!");

        var response = await client.GetAsync(SettingsUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Put_AsAdmin_SavesSettings()
    {
        var client = await ClientForAsync("admin@sitdrive.ba", "Admin123!");

        var update = await client.PutAsJsonAsync(SettingsUrl, Body(2, 14, depositAmount: 150m));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var settings = await client.GetFromJsonAsync<Dictionary<string, object>>(SettingsUrl);
        Assert.Equal("14", settings!["maxRentalDays"].ToString());
        Assert.Equal("150", settings["depositAmount"].ToString());

        // The car details page is public, so a visitor sees the deposit before reserving.
        var car = await _factory.CreateClient()
            .GetFromJsonAsync<Dictionary<string, object>>("api/sitdrive/cars/5001");
        Assert.Equal("150", car!["depositAmount"].ToString());
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("10.555")]
    public async Task Put_InvalidDeposit_ReturnsBadRequest(string deposit)
    {
        var client = await ClientForAsync("admin@sitdrive.ba", "Admin123!");

        var response = await client.PutAsJsonAsync(
            SettingsUrl,
            Body(1, 30, decimal.Parse(deposit, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_MaxBelowMin_ReturnsBadRequest()
    {
        var client = await ClientForAsync("admin@sitdrive.ba", "Admin123!");

        var response = await client.PutAsJsonAsync(SettingsUrl, Body(10, 5));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
