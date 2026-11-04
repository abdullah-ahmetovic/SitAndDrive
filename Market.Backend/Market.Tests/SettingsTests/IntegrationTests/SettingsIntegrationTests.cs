using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Market.Tests.SettingsTests.IntegrationTests;

public class SettingsIntegrationTests : IClassFixture<SettingsIntegrationTests.ApiFactory>
{
    private const string SettingsUrl = "api/sitdrive/settings";

    private readonly ApiFactory _factory;

    public SettingsIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("IntegrationTests");
        }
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

    private static object Body(int minDays, int maxDays) => new
    {
        companyName = "Sit & Drive d.o.o.",
        address = "Zmaja od Bosne 12, Sarajevo",
        email = "info@sitdrive.ba",
        phoneNumber = "+38761111222",
        minRentalDays = minDays,
        maxRentalDays = maxDays,
        cancellationHoursBeforePickup = 48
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

        var update = await client.PutAsJsonAsync(SettingsUrl, Body(2, 14));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var settings = await client.GetFromJsonAsync<Dictionary<string, object>>(SettingsUrl);
        Assert.Equal("14", settings!["maxRentalDays"].ToString());
    }

    [Fact]
    public async Task Put_MaxBelowMin_ReturnsBadRequest()
    {
        var client = await ClientForAsync("admin@sitdrive.ba", "Admin123!");

        var response = await client.PutAsJsonAsync(SettingsUrl, Body(10, 5));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
