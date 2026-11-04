using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.AuthTests.IntegrationTests;

public class RegistrationIntegrationTests : IClassFixture<RegistrationIntegrationTests.ApiFactory>
{
    private const string AuthUrl = "api/auth";

    private readonly HttpClient _client;

    public RegistrationIntegrationTests(ApiFactory factory)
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

    private static object Body(string email, string license, int age = 30) => new
    {
        firstName = "Amar",
        lastName = "Hadzic",
        email,
        password = "Password1!",
        phoneNumber = "+38761222333",
        dateOfBirth = DateTime.UtcNow.AddYears(-age),
        driverLicenseNumber = license
    };

    [Fact]
    public async Task Register_ValidData_CreatesCustomerWhoCanLogIn()
    {
        var register = await _client.PostAsJsonAsync($"{AuthUrl}/register", Body("amar@sitdrive.ba", "DL-2000001"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await _client.PostAsJsonAsync($"{AuthUrl}/login", new { email = "amar@sitdrive.ba", password = "Password1!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Register_ExistingEmail_ReturnsConflict()
    {
        var response = await _client.PostAsJsonAsync($"{AuthUrl}/register", Body("ADMIN@sitdrive.ba", "DL-2000002"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_UnderMinimumAge_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync($"{AuthUrl}/register", Body("young@sitdrive.ba", "DL-2000003", age: 17));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("admin@sitdrive.ba", false)]
    [InlineData("free@sitdrive.ba", true)]
    public async Task EmailAvailable_ReturnsWhetherEmailIsFree(string email, bool expected)
    {
        var available = await _client.GetFromJsonAsync<bool>($"{AuthUrl}/email-available?email={email}");

        Assert.Equal(expected, available);
    }
}
