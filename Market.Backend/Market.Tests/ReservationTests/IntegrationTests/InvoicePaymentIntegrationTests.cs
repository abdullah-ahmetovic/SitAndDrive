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
public class InvoicePaymentIntegrationTests
{
    private const string ReservationsUrl = "api/sitdrive/reservations";
    private const int CarId = 5001;

    private readonly CarApiFactory _factory;

    public InvoicePaymentIntegrationTests(CarApiFactory factory)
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

    /// <summary>Creates, approves and closes a reservation, so it has an invoice in KM.</summary>
    private async Task<int> ClosedReservationWithInvoice()
    {
        var customer = await Customer();
        var admin = await Admin();

        var create = await customer.PostAsJsonAsync(ReservationsUrl, new
        {
            carId = CarId,
            pickupDate = TestDates.Day(220),
            returnDate = TestDates.Day(223)
        });
        create.EnsureSuccessStatusCode();
        var id = await create.Content.ReadFromJsonAsync<int>();

        (await admin.PostAsync($"{ReservationsUrl}/{id}/approve", null)).EnsureSuccessStatusCode();

        // The API only accepts future pickup dates, so the rental is moved into the past before closing.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var reservation = await db.Reservations.SingleAsync(x => x.Id == id);
            reservation.PlannedPickupDate = TestDates.Today.AddDays(-3);
            await db.SaveChangesAsync();
        }

        var close = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/close", new
        {
            returnedDate = TestDates.Today.ToString("yyyy-MM-dd"),
            discount = 0
        });
        close.EnsureSuccessStatusCode();

        return id;
    }

    [Fact]
    public async Task OwnerChoosesEur_AdminRecordsPayment_InvoiceShowsTheSavedPayment()
    {
        var id = await ClosedReservationWithInvoice();
        var customer = await Customer();
        var admin = await Admin();

        var change = await customer.PutAsJsonAsync($"{ReservationsUrl}/{id}/invoice/currency", new { currencyCode = "EUR" });
        var before = await customer.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");

        // The admin confirms the amount and currency shown on the invoice.
        var pay = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/payments",
            new { paymentMethod = PaymentMethod.Card, approvalNumber = 778899, expectedAmount = before!.AmountDue, expectedCurrencyCode = "EUR" });
        var payAgain = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/payments",
            new { paymentMethod = PaymentMethod.Cash, approvalNumber = (long?)null, expectedAmount = before.AmountDue, expectedCurrencyCode = "EUR" });
        var changeAfter = await customer.PutAsJsonAsync($"{ReservationsUrl}/{id}/invoice/currency", new { currencyCode = "BAM" });
        var after = await customer.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal("EUR", before.CurrencyCode);
        Assert.False(before.IsPaid);
        Assert.Equal(Math.Round(before.TotalPrice / 1.95583m, 2, MidpointRounding.AwayFromZero), before.AmountDue);

        Assert.Equal(HttpStatusCode.Created, pay.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, payAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, changeAfter.StatusCode);

        Assert.True(after!.IsPaid);
        var payment = Assert.Single(after.Transactions);
        Assert.Equal("EUR", payment.CurrencyCode);
        Assert.Equal(before.AmountDue, payment.Amount);
        Assert.Equal(1.95583m, payment.ExchangeRate);
        Assert.Equal(after.TotalPrice, payment.AmountInBase);
        Assert.Equal(778899, payment.ApprovalNumber);
    }

    [Fact]
    public async Task AdminRefundsPartOfPayment_InvoiceShowsTheRefundAndWhatIsLeft()
    {
        var id = await ClosedReservationWithInvoice();
        var admin = await Admin();
        var customer = await Customer();

        var refundBefore = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/refunds", new { amount = 10, reason = "Test" });
        var shown = await admin.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");
        (await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/payments",
            new { paymentMethod = PaymentMethod.Cash, approvalNumber = (long?)null, expectedAmount = shown!.AmountDue, expectedCurrencyCode = "BAM" })).EnsureSuccessStatusCode();

        var refund = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/refunds", new { amount = 20, reason = "Auto vraceno ranije" });
        var tooMuch = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/refunds", new { amount = 100000, reason = "Previse" });
        var byCustomer = await customer.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/refunds", new { amount = 1, reason = "Ja" });
        var noReason = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/refunds", new { amount = 1, reason = "" });
        var invoice = await customer.GetFromJsonAsync<InvoiceDto>($"{ReservationsUrl}/{id}/invoice");

        Assert.Equal(HttpStatusCode.Conflict, refundBefore.StatusCode);
        Assert.Equal(HttpStatusCode.Created, refund.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, tooMuch.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        Assert.Equal(20m, invoice!.RefundedAmount);
        Assert.Equal(invoice.TotalPrice - 20m, invoice.RefundableAmount);
        var saved = Assert.Single(invoice.Transactions, t => t.Type == TransactionType.Refund);
        Assert.Equal("BAM", saved.CurrencyCode);
        Assert.Equal(1m, saved.ExchangeRate);
        Assert.Equal(20m, saved.AmountInBase);
        Assert.Equal("Auto vraceno ranije", saved.Reason);
    }

    [Fact]
    public async Task Pay_AsCustomer_ReturnsForbidden()
    {
        var customer = await Customer();

        var response = await customer.PostAsJsonAsync($"{ReservationsUrl}/1/invoice/payments",
            new { paymentMethod = PaymentMethod.Cash });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangeCurrency_AsVisitor_ReturnsUnauthorized()
    {
        var visitor = _factory.CreateClient();

        var response = await visitor.PutAsJsonAsync($"{ReservationsUrl}/1/invoice/currency", new { currencyCode = "EUR" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Pay_CardWithoutApprovalNumber_ReturnsBadRequest()
    {
        var id = await ClosedReservationWithInvoice();
        var admin = await Admin();

        var response = await admin.PostAsJsonAsync($"{ReservationsUrl}/{id}/invoice/payments",
            new { paymentMethod = PaymentMethod.Card });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
