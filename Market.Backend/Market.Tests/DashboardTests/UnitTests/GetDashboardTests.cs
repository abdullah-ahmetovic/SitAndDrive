using Market.Application.Common;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.DashboardTests.UnitTests;

public class GetDashboardTests
{
    // "Today" is 20 June 2030.
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 20, 9, 0, 0, TimeSpan.Zero));

    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        // No static seed here, so the counts include only the cars and reservations below.
        var context = new DatabaseContext(options, _clock);

        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "VW" });
        context.Currencies.Add(new CurrencyEntity { Id = 1, Code = "BAM", Name = "Konvertibilna marka", Symbol = "KM", DecimalPlaces = 2, IsBase = true, IsEnabled = true });
        context.CarModels.AddRange(
            new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" },
            new CarModel { Id = 2, ManufacturerId = 1, Name = "Passat" });
        context.Cars.AddRange(
            new Car { Id = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A01", Vin = "V1", Color = "C", DailyPrice = 50m, Status = EntityStatus.Active },
            new Car { Id = 2, ManufacturerId = 1, CarModelId = 2, LicensePlate = "A02", Vin = "V2", Color = "C", DailyPrice = 80m, Status = EntityStatus.Active },
            new Car { Id = 3, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A03", Vin = "V3", Color = "C", DailyPrice = 50m, Status = EntityStatus.Active },
            new Car { Id = 4, ManufacturerId = 1, CarModelId = 1, LicensePlate = "A04", Vin = "V4", Color = "C", DailyPrice = 50m, Status = EntityStatus.Inactive });

        context.Reservations.AddRange(
            // waiting for a decision
            Reservation(1, carId: 1, new DateTime(2030, 7, 1), 3, ReservationStatus.Pending),
            Reservation(2, carId: 2, new DateTime(2030, 7, 5), 3, ReservationStatus.Pending),
            // car 1 is out today (18th to 22nd)
            Reservation(3, carId: 1, new DateTime(2030, 6, 18), 4, ReservationStatus.Approved),
            // approved, but not picked up yet
            Reservation(4, carId: 3, new DateTime(2030, 6, 25), 2, ReservationStatus.Approved),
            // finished rentals: car 2 twice, car 1 once
            Reservation(5, carId: 2, new DateTime(2030, 5, 1), 2, ReservationStatus.Completed),
            Reservation(6, carId: 2, new DateTime(2030, 6, 1), 3, ReservationStatus.Completed),
            Reservation(7, carId: 1, new DateTime(2030, 6, 5), 1, ReservationStatus.Completed),
            Reservation(8, carId: 3, new DateTime(2030, 6, 8), 1, ReservationStatus.Cancelled));

        context.Invoices.AddRange(
            new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Kupac", Id = 5, FirmId = 7, ReservationId = 5, TotalPrice = 160m },
            new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Kupac", Id = 6, FirmId = 7, ReservationId = 6, TotalPrice = 240m },
            new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Kupac", Id = 7, FirmId = 7, ReservationId = 7, TotalPrice = 50m });

        context.Transactions.AddRange(
            Payment(5, new DateTime(2030, 5, 3), 160m),
            Payment(6, new DateTime(2030, 6, 4), 240m),
            Payment(7, new DateTime(2030, 6, 6), 50m),
            new Transaction { FirmId = 7, InvoiceId = 6, Type = TransactionType.Refund, CurrencyId = 1, Amount = 40m, ExchangeRate = 1m, AmountInBase = 40m, PaidAt = new DateTime(2030, 6, 10), Reason = "Test" },
            // older than the six months in the chart
            Payment(5, new DateTime(2029, 11, 30), 999m));

        context.CarReviews.AddRange(
            new CarReview { FirmId = 7, ReservationId = 5, Rating = 5 },
            new CarReview { FirmId = 7, ReservationId = 6, Rating = 4 });

        context.SaveChanges();
        return context;
    }

    private static Reservation Reservation(int id, int carId, DateTime pickup, int days, ReservationStatus status) => new()
    {
        Id = id,
        FirmId = 7,
        CarId = carId,
        CustomerId = 1,
        PlannedPickupDate = pickup,
        DaysCount = days,
        Status = status
    };

    private static Transaction Payment(int invoiceId, DateTime paidAt, decimal km) => new()
    {
        FirmId = 7,
        InvoiceId = invoiceId,
        Type = TransactionType.Payment,
        CurrencyId = 1,
        Amount = km,
        ExchangeRate = 1m,
        AmountInBase = km,
        PaidAt = paidAt,
        PaymentMethod = PaymentMethod.Cash
    };

    private async Task<DashboardDto> Get(DatabaseContext context) =>
        await new GetDashboardQueryHandler(context, _clock).Handle(new GetDashboardQuery(), default);

    [Fact]
    public async Task Counts_PendingReservationsActiveRentalsAndFleetUse()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(2, dashboard.PendingReservations);
        Assert.Equal(1, dashboard.ActiveRentals);
        Assert.Equal(3, dashboard.ActiveCars); // the inactive car is not counted
        Assert.Equal(33.3m, dashboard.FleetUtilizationPercent); // 1 of 3 cars is out
    }

    [Fact]
    public async Task ActiveRentals_IncludeAnApprovedRentalPastItsReturnDayThatIsNotClosed()
    {
        using var context = GetInMemoryDbContext();
        // Car 3 should have come back on 12 June; the rental is not closed, so the car is still out.
        context.Reservations.Add(Reservation(9, carId: 3, new DateTime(2030, 6, 10), 2, ReservationStatus.Approved));
        context.SaveChanges();

        var dashboard = await Get(context);

        Assert.Equal(2, dashboard.ActiveRentals);
        Assert.Equal(66.7m, dashboard.FleetUtilizationPercent);
    }

    [Fact]
    public async Task Revenue_IsPaymentsMinusRefundsInKm_ForTheLastSixMonths()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(6, dashboard.RevenueByMonth.Count);
        Assert.Equal((2030, 1), (dashboard.RevenueByMonth.First().Year, dashboard.RevenueByMonth.First().Month));
        Assert.Equal((2030, 6), (dashboard.RevenueByMonth.Last().Year, dashboard.RevenueByMonth.Last().Month));
        Assert.Equal(160m, dashboard.RevenueByMonth.Single(x => x.Month == 5).Amount);
        Assert.Equal(250m, dashboard.RevenueThisMonth); // 240 + 50 - 40 refund
        Assert.Equal(0m, dashboard.RevenueByMonth.Single(x => x.Month == 1).Amount); // the 2029 payment is outside the chart
    }

    [Fact]
    public async Task Revenue_CountsMonthsInBosnianTime()
    {
        using var context = GetInMemoryDbContext();
        // 22:30 UTC on 30 June is 00:30 on 1 July in BiH (summer time, UTC+2), so the payment belongs to July.
        context.Invoices.Add(new Invoice { CarName = "VW Golf", LicensePlate = "A11", CustomerName = "Test Kupac", Id = 9, FirmId = 7, ReservationId = 4, TotalPrice = 100m });
        context.Transactions.Add(Payment(9, new DateTime(2030, 6, 30, 22, 30, 0, DateTimeKind.Utc), 100m));
        context.SaveChanges();
        _clock.SetUtcNow(new DateTimeOffset(2030, 7, 1, 8, 0, 0, TimeSpan.Zero));
        _clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

        var dashboard = await Get(context);

        Assert.Equal(100m, dashboard.RevenueThisMonth);
        Assert.Equal(250m, dashboard.RevenueByMonth.Single(x => x.Month == 6).Amount);
    }

    [Fact]
    public async Task ReservationsByStatus_ListsEveryStatusAlsoWithZero()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(Enum.GetValues<ReservationStatus>().Length, dashboard.ReservationsByStatus.Count);
        Assert.Equal(2, dashboard.ReservationsByStatus.Single(x => x.Status == ReservationStatus.Pending).Count);
        Assert.Equal(3, dashboard.ReservationsByStatus.Single(x => x.Status == ReservationStatus.Completed).Count);
        Assert.Equal(0, dashboard.ReservationsByStatus.Single(x => x.Status == ReservationStatus.Rejected).Count);
    }

    [Fact]
    public async Task TopCars_AreOrderedByFinishedRentals()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(2, dashboard.TopCars.Count);
        Assert.Equal("A02", dashboard.TopCars[0].LicensePlate);
        Assert.Equal(2, dashboard.TopCars[0].Rentals);
        Assert.Equal(400m, dashboard.TopCars[0].Revenue);
        Assert.Equal("VW Passat", dashboard.TopCars[0].CarName);
        Assert.Equal("A01", dashboard.TopCars[1].LicensePlate);
    }

    [Fact]
    public async Task Ratings_ShowAverageAndCount()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(4.5m, dashboard.AverageRating);
        Assert.Equal(2, dashboard.ReviewCount);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsZerosWithoutErrors()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new DatabaseContext(options, _clock);

        var dashboard = await Get(context);

        Assert.Equal(0, dashboard.PendingReservations);
        Assert.Equal(0m, dashboard.FleetUtilizationPercent);
        Assert.Null(dashboard.AverageRating);
        Assert.Empty(dashboard.TopCars);
        Assert.All(dashboard.RevenueByMonth, x => Assert.Equal(0m, x.Amount));
    }

    [Fact]
    public async Task RecentTransactions_NewestFirstWithCarAndCurrency()
    {
        using var context = GetInMemoryDbContext();

        var dashboard = await Get(context);

        Assert.Equal(GetDashboardQuery.RecentTransactionsCount, dashboard.RecentTransactions.Count);
        var latest = dashboard.RecentTransactions[0];
        Assert.Equal(TransactionType.Refund, latest.Type);
        Assert.Equal("VW Passat", latest.CarName);
        Assert.Equal(6, latest.ReservationId);
        Assert.Equal("BAM", latest.CurrencyCode);
        Assert.Equal(new DateTime(2030, 6, 6), dashboard.RecentTransactions[1].PaidAt);
        Assert.Equal("VW Golf", dashboard.RecentTransactions[1].CarName);
        Assert.Equal(new DateTime(2029, 11, 30), dashboard.RecentTransactions[4].PaidAt);
    }
}
