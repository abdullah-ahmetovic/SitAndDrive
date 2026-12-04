using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using Market.Domain.SitDrive.Enums;
using Market.Infrastructure.Database;
using Market.Tests.CarTests.IntegrationTests;
using Microsoft.Extensions.DependencyInjection;

namespace Market.Tests.ReservationTests.IntegrationTests;

[Collection(CarApiCollection.Name)]
public class CloseReservationIntegrationTests
{
    private const string ReservationsUrl = "api/sitdrive/reservations";
    private const int CarId = 5001;
    private const decimal CarDailyPrice = 85m;

    private readonly CarApiFactory _factory;

    public CloseReservationIntegrationTests(CarApiFactory factory)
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

    /// <summary>Puts a rental in the past, because the API only accepts future pickup dates.</summary>
    private async Task MovePickupToThePast(int reservationId, int daysAgo)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var reservation = await db.Reservations.SingleAsync(x => x.Id == reservationId);
        reservation.PlannedPickupDate = DateTime.UtcNow.Date.AddDays(-daysAgo);
        await db.SaveChangesAsync();
    }

    private async Task<int> ApprovedReservationPickedUp(int daysAgo)
    {
        var customer = await LoggedInClient("customer@sitdrive.ba", "Customer123!");
        var admin = await LoggedInClient("admin@sitdrive.ba", "Admin123!");

        var create = await customer.PostAsJsonAsync(ReservationsUrl, new
        {
            carId = CarId,
            pickupDate = TestDates.Day(210),
            returnDate = TestDates.Day(213)
        });
        create.EnsureSuccessStatusCode();
        var id = await create.Content.ReadFromJsonAsync<int>();

        (await admin.PostAsync($"{ReservationsUrl}/{id}/approve", null)).EnsureSuccessStatusCode();
        await MovePickupToThePast(id, daysAgo);

        return id;
    }

    [Fact]
    public async Task Close_CreatesInvoiceThatBothAdminAndOwnerCanRead()
    {
        var id = await ApprovedReservationPickedUp(daysAgo: 3);
        var admin = await LoggedInClient("admin@sitdrive.ba", "Admin123!");
        var customer = await LoggedInClient("customer@sitdrive.ba", "Customer123!");

        var close = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/close", new
        {
            returnedDate = DateTime.UtcNow.Date.ToString("yyyy-MM-dd"),
            discount = 5
        });
        var closeAgain = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/close", new
        {
            returnedDate = DateTime.UtcNow.Date.ToString("yyyy-MM-dd"),
            discount = 0
        });
        var byAdmin = await admin.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");
        var byOwner = await customer.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");

        Assert.Equal(HttpStatusCode.Created, close.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, closeAgain.StatusCode);
        Assert.Equal(3, byAdmin!.DaysUsed);
        Assert.Equal(3 * CarDailyPrice, byAdmin.BasePrice);
        Assert.Equal(3 * CarDailyPrice - 5, byAdmin.TotalPrice);
        Assert.Equal("Test Customer", byAdmin.CustomerName);
        Assert.Equal(byAdmin.TotalPrice, byOwner!.TotalPrice);

        var pdf = await customer.GetAsync($"{ReservationsUrl}/{id}/invoice/pdf");

        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Close_AsCustomer_ReturnsForbidden()
    {
        var customer = await LoggedInClient("customer@sitdrive.ba", "Customer123!");

        var response = await customer.PostAsJsonAsync($"{ReservationsUrl}/1/close", new
        {
            returnedDate = "2020-01-01",
            discount = 0
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("invoice")]
    [InlineData("invoice/pdf")]
    public async Task Invoice_Anonymous_ReturnsUnauthorized(string path)
    {
        var response = await _factory.CreateClient().GetAsync($"{ReservationsUrl}/1/{path}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetInvoice_NoInvoice_ReturnsNotFound()
    {
        var admin = await LoggedInClient("admin@sitdrive.ba", "Admin123!");

        var response = await admin.GetAsync($"{ReservationsUrl}/999999/invoice");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
