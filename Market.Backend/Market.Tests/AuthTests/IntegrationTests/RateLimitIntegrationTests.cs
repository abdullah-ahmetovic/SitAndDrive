using System.Net;
using System.Net.Http.Json;
using Market.Shared.Dtos;

namespace Market.Tests.AuthTests.IntegrationTests;

public class RateLimitIntegrationTests : IClassFixture<RateLimitIntegrationTests.ApiFactory>
{
    private readonly HttpClient _client;

    public RateLimitIntegrationTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>The API with only 2 account requests per minute, so the test reaches the limit fast.</summary>
    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("IntegrationTests");
            builder.UseSetting("RateLimiting:AuthPermitLimit", "2");
        }
    }

    [Fact]
    public async Task EmailCheck_OverTheLimit_Returns429()
    {
        const string url = "api/auth/email-available?email=someone@test.ba";

        var first = await _client.GetAsync(url);
        var second = await _client.GetAsync(url);
        var third = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        var error = await third.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("too_many_requests", error!.Code);
    }
}
