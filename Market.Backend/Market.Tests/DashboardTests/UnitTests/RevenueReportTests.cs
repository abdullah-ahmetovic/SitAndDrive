using System.Text;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Market.Infrastructure.Common;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.DashboardTests.UnitTests;

public class RevenueReportTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 20, 9, 0, 0, TimeSpan.Zero));

    public RevenueReportTests() => _clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new DatabaseContext(options, _clock);

        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "VW" });
        context.CarModels.Add(new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" });
        context.Currencies.AddRange(
            new CurrencyEntity { Id = 1, Code = "BAM", Name = "Konvertibilna marka", Symbol = "KM", DecimalPlaces = 2, IsBase = true, IsEnabled = true },
            new CurrencyEntity { Id = 2, Code = "EUR", Name = "Euro", Symbol = "€", DecimalPlaces = 2, IsEnabled = true });
        context.Cars.Add(new Car { Id = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A01", Vin = "V1", Color = "C", DailyPrice = 50m, Status = EntityStatus.Active });
        context.Reservations.Add(new Reservation
        {
            Id = 1, FirmId = 7, CarId = 1, CustomerId = 1, PlannedPickupDate = new DateTime(2030, 5, 1),
            DaysCount = 2, DailyPrice = 50m, Status = ReservationStatus.Completed
        });
        context.Invoices.Add(new Invoice { CarName = "VW Golf", LicensePlate = "A01", CustomerName = "Test Kupac", Id = 1, FirmId = 7, ReservationId = 1, TotalPrice = 100m });

        context.Transactions.AddRange(
            // 31 May 22:30 UTC is 1 June 00:30 in BiH: inside a June report.
            Transaction(TransactionType.Payment, new DateTime(2030, 5, 31, 22, 30, 0), 100m, 100m, currencyId: 1),
            // 51.13 EUR paid, 100 KM in the base currency.
            Transaction(TransactionType.Payment, new DateTime(2030, 6, 10, 9, 0, 0), 51.13m, 100m, currencyId: 2),
            Transaction(TransactionType.Refund, new DateTime(2030, 6, 12, 9, 0, 0), 20m, 20m, currencyId: 1),
            // 30 June 22:30 UTC is already 1 July in BiH: outside.
            Transaction(TransactionType.Payment, new DateTime(2030, 6, 30, 22, 30, 0), 999m, 999m, currencyId: 1));

        context.SaveChanges();
        return context;
    }

    private static Transaction Transaction(TransactionType type, DateTime paidAtUtc, decimal amount, decimal km, int currencyId) => new()
    {
        FirmId = 7,
        InvoiceId = 1,
        Type = type,
        CurrencyId = currencyId,
        Amount = amount,
        ExchangeRate = km / amount,
        AmountInBase = km,
        PaidAt = paidAtUtc,
        PaymentMethod = PaymentMethod.Cash,
        Reason = type == TransactionType.Refund ? "Test" : null
    };

    private Task<RevenueReportDto> Get(DatabaseContext context, DateTime from, DateTime to) =>
        new GetRevenueReportQueryHandler(context, _clock).Handle(new GetRevenueReportQuery(from, to), default);

    [Fact]
    public async Task Report_TakesTheDaysInBosniaTime()
    {
        using var context = GetInMemoryDbContext();

        var report = await Get(context, new DateTime(2030, 6, 1), new DateTime(2030, 6, 30));

        Assert.Equal(3, report.Lines.Count);
        Assert.Equal(new DateTime(2030, 6, 1, 0, 30, 0), report.Lines[0].PaidAt); // shown in BiH time
        Assert.Equal("VW Golf", report.Lines[0].CarName);
    }

    [Fact]
    public async Task Report_CountsRefundsAgainstPaymentsInKm()
    {
        using var context = GetInMemoryDbContext();

        var report = await Get(context, new DateTime(2030, 6, 1), new DateTime(2030, 6, 30));

        Assert.Equal(200m, report.PaymentsTotal); // the EUR payment counts as 100 KM
        Assert.Equal(20m, report.RefundsTotal);
        Assert.Equal(180m, report.NetRevenue);
        Assert.Contains(report.Lines, x => x.CurrencyCode == "EUR" && x.Amount == 51.13m);
    }

    [Fact]
    public async Task Report_ForADayWithoutPayments_IsEmpty()
    {
        using var context = GetInMemoryDbContext();

        var report = await Get(context, new DateTime(2030, 6, 15), new DateTime(2030, 6, 15));

        Assert.Empty(report.Lines);
        Assert.Equal(0m, report.NetRevenue);
    }

    [Theory]
    [InlineData("2030-06-10", "2030-06-01", false)] // "to" before "from"
    [InlineData("2030-01-01", "2031-01-02", false)] // 367 days is too long
    [InlineData("2030-01-01", "2031-01-01", true)]  // 366 days, both included
    [InlineData("2030-01-01", "2030-12-31", true)]
    [InlineData("2030-06-10", "2030-06-10", true)]
    public void Validator_ChecksThePeriod(string from, string to, bool valid)
    {
        var result = new GetRevenueReportQueryValidator()
            .Validate(new GetRevenueReportQuery(DateTime.Parse(from), DateTime.Parse(to)));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void Validator_MissingToDate_GivesOneMessage()
    {
        var result = new GetRevenueReportQueryValidator()
            .Validate(new GetRevenueReportQuery(new DateTime(2030, 6, 1), default));

        Assert.Equal("Unesite datum do.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public async Task Pdf_IsAPdfFile()
    {
        using var context = GetInMemoryDbContext();
        var report = await Get(context, new DateTime(2030, 6, 1), new DateTime(2030, 6, 30));

        var pdf = new RevenueReportPdfGenerator().Generate(report);

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
