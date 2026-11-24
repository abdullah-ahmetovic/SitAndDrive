using Market.Application.Modules.Finance.Currencies.Queries.Convert;
using Market.Application.Modules.Finance.Currencies.Queries.List;
using Market.Shared.Dtos;
using Market.Tests.CarTests.IntegrationTests;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Market.Tests.CurrencyTests.IntegrationTests;

// Adapted from the 2026/27 course starter to the shared test API and the Sit & Drive test users.
[Collection(CarApiCollection.Name)]
public class CurrenciesIntegrationTests
{
    private readonly CarApiFactory _factory;

    public CurrenciesIntegrationTests(CarApiFactory factory)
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

    private Task<HttpClient> AdminClientAsync() => ClientForAsync("admin@sitdrive.ba", "Admin123!");

    [Fact]
    public async Task Get_Currencies_Anonymous_ReturnsSeededCurrenciesWithBaseFirst()
    {
        var client = _factory.CreateClient(); // no Bearer token

        var currencies = await client.GetFromJsonAsync<List<ListCurrenciesQueryDto>>("/Currencies");

        Assert.NotNull(currencies);
        Assert.Equal(["BAM", "CHF", "EUR", "GBP", "RSD", "USD"], currencies.Select(c => c.Code));
        Assert.True(currencies[0].IsBase);
        Assert.Equal(1m, currencies[0].RateToBase);
        Assert.Equal(1.95583m, currencies.Single(c => c.Code == "EUR").RateToBase);
    }

    [Fact]
    public async Task Get_Convert_Anonymous_ConvertsWithFixedEurRate()
    {
        var client = _factory.CreateClient();

        var result = await client.GetFromJsonAsync<ConvertCurrencyQueryDto>("/Currencies/convert?amount=100&from=eur&to=BAM");

        Assert.NotNull(result);
        Assert.Equal("EUR", result.From);
        Assert.Equal(195.58m, result.ConvertedAmount);
    }

    [Fact]
    public async Task Get_Rates_Anonymous_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/Currencies/rates");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_Rates_AsCustomer_ReturnsForbidden()
    {
        var client = await ClientForAsync("customer@sitdrive.ba", "Customer123!");

        var response = await client.GetAsync("/Currencies/rates");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_RefreshRates_ProviderNone_ReturnsConflict()
    {
        // appsettings.json has "ExchangeRates:Provider": "None", so no network call is made.
        var client = await AdminClientAsync();

        var response = await client.PostAsync("/Currencies/rates/refresh", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Contains("ExchangeRates", error!.Message);
    }

    [Theory]
    // The validator checks only the format of the code; whether the currency exists
    // and is not the base currency needs the database, so the handler checks it.
    [InlineData("XYZ", HttpStatusCode.NotFound)]
    [InlineData("BAM", HttpStatusCode.Conflict)]
    [InlineData("US", HttpStatusCode.BadRequest)]
    public async Task Post_Rate_CurrencyCode_IsCheckedByValidatorOrHandler(string code, HttpStatusCode expected)
    {
        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync("/Currencies/rates",
            new { CurrencyCode = code, RateToBase = 1.5m, ValidFromUtc = DateTime.UtcNow });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Post_Rate_AsAdmin_IsUsedForConversionFromItsDate()
    {
        var client = await AdminClientAsync();
        var validFrom = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var create = await client.PostAsJsonAsync("/Currencies/rates",
            new { CurrencyCode = "USD", RateToBase = 2m, ValidFromUtc = validFrom });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var result = await client.GetFromJsonAsync<ConvertCurrencyQueryDto>(
            "/Currencies/convert?amount=10&from=USD&to=BAM&atUtc=2030-02-01T00:00:00Z");

        Assert.NotNull(result);
        Assert.Equal(20m, result.ConvertedAmount);
        Assert.Equal(validFrom, result.RateDateUtc);
    }
}
