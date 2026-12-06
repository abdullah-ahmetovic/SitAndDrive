using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;
using Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Market.Infrastructure.Common;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class InvoicePaymentTests
{
    private const int OwnerPersonId = 10;
    private const int OtherPersonId = 11;
    private const int ReservationId = 1;
    private const int UsdCurrencyId = 3; // see StaticDataSeeder
    private const decimal Total = 409.50m;

    private static readonly DateTime Jan1 = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Jul1 = new(2030, 7, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 20, 9, 0, 0, TimeSpan.Zero));

    private sealed class FakeCurrentUser(int? userId, bool isAdmin = false) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => isAdmin;
    }

    /// <summary>
    /// Static seed (KM, EUR = 1.95583 KM, USD...) plus two USD rates: 1.80 KM from 1 Jan and 1.70 KM from 1 Jul 2030,
    /// and one invoice of 409.50 KM for the owner's reservation.
    /// </summary>
    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new DatabaseContext(options, _clock);
        context.Database.EnsureCreated(); // applies HasData from StaticDataSeeder

        context.ExchangeRates.AddRange(
            new ExchangeRateEntity { CurrencyId = UsdCurrencyId, RateToBase = 1.80m, ValidFromUtc = Jan1, Source = "Test" },
            new ExchangeRateEntity { CurrencyId = UsdCurrencyId, RateToBase = 1.70m, ValidFromUtc = Jul1, Source = "Test" });

        // The invoice query reads the car and the customer's name.
        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "VW" });
        context.CarModels.Add(new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" });
        context.Cars.Add(new Car { Id = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A11-B-222", Vin = "V", Color = "C", DailyPrice = 81.90m });
        context.People.AddRange(
            new Person { Id = OwnerPersonId, FirstName = "Test", LastName = "Owner", Email = "owner@test.ba", PhoneNumber = "061", PasswordHash = "x" },
            new Person { Id = OtherPersonId, FirstName = "Test", LastName = "Other", Email = "other@test.ba", PhoneNumber = "062", PasswordHash = "x" });
        context.Customers.AddRange(
            new Customer { Id = 1, PersonId = OwnerPersonId, DriverLicenseNumber = "DL-1" },
            new Customer { Id = 2, PersonId = OtherPersonId, DriverLicenseNumber = "DL-2" });
        context.Reservations.Add(new Reservation
        {
            Id = ReservationId,
            FirmId = 7,
            CarId = 1,
            CustomerId = 1,
            PlannedPickupDate = new DateTime(2030, 6, 10),
            DaysCount = 5,
            Status = ReservationStatus.Completed
        });
        context.Invoices.Add(new Invoice
        {
            CarName = "VW Golf", LicensePlate = "A11-B-222", CustomerName = "Test Owner",
            Id = 1,
            FirmId = 7,
            ReservationId = ReservationId,
            BasePrice = Total,
            DaysUsed = 5,
            TotalPrice = Total
        });
        context.SaveChanges();

        return context;
    }

    private Task ChangeCurrency(DatabaseContext context, string code, int? userId = OwnerPersonId, bool isAdmin = false) =>
        new ChangeInvoiceCurrencyCommandHandler(context, new FakeCurrentUser(userId, isAdmin), new CurrencyConverter(context, _clock))
            .Handle(new ChangeInvoiceCurrencyCommand(ReservationId, code), default);

    /// <summary>Pays like the admin on the invoice screen: the amount and currency shown are sent for confirmation.</summary>
    private async Task<int> Pay(DatabaseContext context, PaymentMethod method = PaymentMethod.Cash, long? approval = null)
    {
        var shown = await GetInvoice(context);
        return await PayConfirmed(context, shown.AmountDue!.Value, shown.CurrencyCode, method, approval);
    }

    private Task<int> PayConfirmed(DatabaseContext context, decimal amount, string currency,
        PaymentMethod method = PaymentMethod.Cash, long? approval = null) =>
        new PayInvoiceCommandHandler(context, new CurrencyConverter(context, _clock), _clock)
            .Handle(new PayInvoiceCommand(ReservationId, new PayInvoiceRequestDto(method, approval, amount, currency)), default);

    private Task<InvoiceDto> GetInvoice(DatabaseContext context, int userId = OwnerPersonId) =>
        new GetInvoiceQueryHandler(context, new FakeCurrentUser(userId), new CurrencyConverter(context, _clock))
            .Handle(new GetInvoiceQuery(ReservationId), default);

    [Fact]
    public async Task Pay_InKm_SavesTheTotalWithRateOne()
    {
        using var context = GetInMemoryDbContext();

        var id = await Pay(context);

        var payment = context.Transactions.Single(x => x.Id == id);
        Assert.Equal(TransactionType.Payment, payment.Type);
        Assert.Equal(CurrencyEntity.BaseCurrencyId, payment.CurrencyId);
        Assert.Equal(Total, payment.Amount);
        Assert.Equal(1m, payment.ExchangeRate);
        Assert.Equal(Total, payment.AmountInBase);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, payment.PaidAt);
    }

    [Fact]
    public async Task Pay_InEur_SavesCurrencyAmountAndAppliedRate()
    {
        using var context = GetInMemoryDbContext();
        await ChangeCurrency(context, "eur");

        var id = await Pay(context, PaymentMethod.Card, 123456);

        // 409.50 / 1.95583 = 209.3740... → 209.37 EUR
        var payment = context.Transactions.Single(x => x.Id == id);
        Assert.Equal(2, payment.CurrencyId);
        Assert.Equal(209.37m, payment.Amount);
        Assert.Equal(1.95583m, payment.ExchangeRate);
        Assert.Equal(Total, payment.AmountInBase);
        Assert.Equal(123456, payment.ApprovalNumber);
    }

    [Fact]
    public async Task Pay_UsesTheRateValidAtThePaymentMoment()
    {
        using var context = GetInMemoryDbContext();
        await ChangeCurrency(context, "USD");

        // On 20 June the 1.80 rate is valid: 409.50 / 1.80 = 227.50 USD
        var june = await Pay(context);
        Assert.Equal(227.50m, context.Transactions.Single(x => x.Id == june).Amount);
        Assert.Equal(1.80m, context.Transactions.Single(x => x.Id == june).ExchangeRate);

        // A new rate later does not change the saved payment.
        _clock.SetUtcNow(new DateTimeOffset(2030, 7, 5, 9, 0, 0, TimeSpan.Zero));
        var invoice = await GetInvoice(context);
        Assert.Equal(227.50m, invoice.AmountDue);
        Assert.Equal(1.80m, invoice.RateToBase);
    }

    [Fact]
    public async Task Pay_AfterTheRateChanged_IsRejected_AndNothingIsSaved()
    {
        using var context = GetInMemoryDbContext();
        await ChangeCurrency(context, "USD");
        var shown = await GetInvoice(context); // 227.50 USD with the 1.80 rate

        // The admin confirms later, when the 1.70 rate is valid: now it would be 240.88 USD.
        _clock.SetUtcNow(new DateTimeOffset(2030, 7, 5, 9, 0, 0, TimeSpan.Zero));

        var error = await Assert.ThrowsAsync<MarketBusinessRuleException>(
            () => PayConfirmed(context, shown.AmountDue!.Value, "USD"));
        Assert.Equal("invoice.amount_changed", error.Code);
        Assert.Empty(context.Transactions);
    }

    [Fact]
    public async Task Pay_InAnotherCurrencyThanTheInvoice_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        await ChangeCurrency(context, "EUR");

        // The admin still had the KM invoice on the screen.
        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => PayConfirmed(context, Total, "BAM"));
        Assert.Empty(context.Transactions);
    }

    [Fact]
    public async Task Pay_PositiveInvoiceRoundedToZero_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        // A currency with a huge rate: 409.50 KM would be 0.00 of it.
        context.ExchangeRates.Add(new ExchangeRateEntity { CurrencyId = UsdCurrencyId, RateToBase = 100000m, ValidFromUtc = Jan1.AddDays(1), Source = "Test" });
        await context.SaveChangesAsync();
        await ChangeCurrency(context, "USD");

        var error = await Assert.ThrowsAsync<MarketBusinessRuleException>(() => PayConfirmed(context, 0m, "USD"));
        Assert.Equal("invoice.amount_zero", error.Code);
    }

    [Fact]
    public async Task Pay_Twice_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        await Pay(context);

        await Assert.ThrowsAsync<MarketConflictException>(() => Pay(context));
        Assert.Single(context.Transactions);
    }

    [Fact]
    public async Task Pay_MissingInvoice_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        var handler = new PayInvoiceCommandHandler(context, new CurrencyConverter(context, _clock), _clock);

        await Assert.ThrowsAsync<MarketNotFoundException>(() => handler.Handle(
            new PayInvoiceCommand(99, new PayInvoiceRequestDto(PaymentMethod.Cash, null, Total, "BAM")), default));
    }

    [Fact]
    public async Task ChangeCurrency_BeforePayment_ShowsTheAmountWithTodaysRate()
    {
        using var context = GetInMemoryDbContext();

        await ChangeCurrency(context, "EUR");
        var invoice = await GetInvoice(context);

        Assert.Equal("EUR", invoice.CurrencyCode);
        Assert.False(invoice.IsPaid);
        Assert.Equal(209.37m, invoice.AmountDue);
        Assert.Equal(1.95583m, invoice.RateToBase);
    }

    [Fact]
    public async Task ChangeCurrency_AfterPayment_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        await Pay(context);

        await Assert.ThrowsAsync<MarketConflictException>(() => ChangeCurrency(context, "EUR"));
    }

    [Fact]
    public async Task ChangeCurrency_OtherCustomersInvoice_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => ChangeCurrency(context, "EUR", OtherPersonId));
    }

    [Fact]
    public async Task ChangeCurrency_AsAdmin_IsAllowed()
    {
        using var context = GetInMemoryDbContext();

        await ChangeCurrency(context, "USD", userId: 99, isAdmin: true);

        Assert.Equal(UsdCurrencyId, context.Invoices.Single().CurrencyId);
    }

    [Fact]
    public async Task ChangeCurrency_UnknownCurrency_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => ChangeCurrency(context, "XYZ"));
        Assert.Equal(CurrencyEntity.BaseCurrencyId, context.Invoices.Single().CurrencyId);
    }

    [Fact]
    public async Task ChangeCurrency_CurrencyWithoutRate_ThrowsBusinessRule()
    {
        using var context = GetInMemoryDbContext();

        // CHF has no rate in this database.
        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => ChangeCurrency(context, "CHF"));
    }

    [Theory]
    [InlineData(PaymentMethod.Card, null, false)]
    [InlineData(PaymentMethod.Card, 0L, false)]
    [InlineData(PaymentMethod.Card, 123456L, true)]
    [InlineData(PaymentMethod.Cash, null, true)]
    [InlineData(PaymentMethod.Cash, 123456L, false)]
    [InlineData((PaymentMethod)1, null, false)] // a number that is not a payment method
    public void PayValidator_ChecksMethodAndApprovalNumber(PaymentMethod method, long? approval, bool isValid)
    {
        var result = new PayInvoiceCommandValidator()
            .Validate(new PayInvoiceCommand(ReservationId, new PayInvoiceRequestDto(method, approval, Total, "BAM")));

        Assert.Equal(isValid, result.IsValid);
    }
}
