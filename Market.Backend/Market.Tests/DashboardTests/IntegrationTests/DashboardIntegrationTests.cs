using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;
using Market.Tests.CarTests.IntegrationTests;

namespace Market.Tests.DashboardTests.IntegrationTests;

[Collection(CarApiCollection.Name)]
public class DashboardIntegrationTests
{
    private const string DashboardUrl = "api/sitdrive/dashboard";

    private readonly CarApiFactory _factory;

    public DashboardIntegrationTests(CarApiFactory factory)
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

    [Fact]
    public async Task Get_AsAdmin_ReturnsTheDashboard()
    {
        var admin = await LoggedInClient("admin@sitdrive.ba", "Admin123!");

        var dashboard = await admin.GetFromJsonAsync<DashboardDto>(DashboardUrl);

        Assert.NotNull(dashboard);
        Assert.True(dashboard.ActiveCars > 0);
        Assert.Equal(GetDashboardQuery.RevenueMonths, dashboard.RevenueByMonth.Count);
    }

    [Fact]
    public async Task Get_AsCustomer_ReturnsForbidden()
    {
        var customer = await LoggedInClient("customer@sitdrive.ba", "Customer123!");

        var response = await customer.GetAsync(DashboardUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_AsVisitor_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync(DashboardUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
