using System.Net;
using System.Net.Http.Json;
using Market.Application.Modules.Auth.Commands.Login;
using Market.Shared.Dtos;

namespace Market.Tests.AuthTests.IntegrationTests;

public class LoginIntegrationTests : IClassFixture<LoginIntegrationTests.ApiFactory>
{
    private const string AuthUrl = "api/auth";

    private readonly HttpClient _client;

    public LoginIntegrationTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("IntegrationTests");
        }
    }

    [Theory]
    [InlineData("admin@sitdrive.ba", "WrongPassword1!")] // wrong password
    [InlineData("nobody@sitdrive.ba", "Admin123!")]      // unknown email
    public async Task Login_WrongCredentials_Returns401WithTheSameMessage(string email, string password)
    {
        var response = await _client.PostAsJsonAsync($"{AuthUrl}/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("unauthorized", error!.Code);
        Assert.Equal("Pogrešan email ili lozinka.", error.Message); // does not reveal which emails exist
    }

    [Fact]
    public async Task Refresh_RotatesTheToken_AndTheOldOneReturns401()
    {
        var login = await _client.PostAsJsonAsync($"{AuthUrl}/login", new { email = "customer@sitdrive.ba", password = "Customer123!" });
        var tokens = await login.Content.ReadFromJsonAsync<LoginCommandDto>();

        var first = await _client.PostAsJsonAsync($"{AuthUrl}/refresh", new { refreshToken = tokens!.RefreshToken });
        var again = await _client.PostAsJsonAsync($"{AuthUrl}/refresh", new { refreshToken = tokens.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode); // revoked by the first refresh
    }

    [Fact]
    public async Task Refresh_UnknownToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync($"{AuthUrl}/refresh", new { refreshToken = "not-a-real-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
