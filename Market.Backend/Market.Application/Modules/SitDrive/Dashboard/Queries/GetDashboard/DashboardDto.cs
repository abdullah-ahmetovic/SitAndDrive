namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;

public sealed class DashboardDto
{
    /// <summary>Reservations that wait for the admin's decision.</summary>
    public int PendingReservations { get; init; }

    /// <summary>Approved rentals whose car is out today.</summary>
    public int ActiveRentals { get; init; }

    public int ActiveCars { get; init; }

    /// <summary>Share of active cars that are rented out today, 0-100.</summary>
    public decimal FleetUtilizationPercent { get; init; }

    /// <summary>Payments minus refunds this month, in KM.</summary>
    public decimal RevenueThisMonth { get; init; }

    public decimal? AverageRating { get; init; }
    public int ReviewCount { get; init; }

    public List<StatusCountDto> ReservationsByStatus { get; init; } = new();
    public List<MonthRevenueDto> RevenueByMonth { get; init; } = new();
    public List<TopCarDto> TopCars { get; init; } = new();
    public List<RecentTransactionDto> RecentTransactions { get; init; } = new();
}

public sealed record StatusCountDto(ReservationStatus Status, int Count);

public sealed record MonthRevenueDto(int Year, int Month, decimal Amount);

/// <param name="Revenue">Sum of the invoices of the finished rentals, in KM (refunds are not subtracted here).</param>
public sealed record TopCarDto(int CarId, string CarName, string LicensePlate, int Rentals, decimal Revenue);

/// <param name="Amount">In the payment currency, as the customer paid or got it back.</param>
/// <param name="AmountInBase">The same amount in KM.</param>
public sealed record RecentTransactionDto(
    int Id,
    int ReservationId,
    string CarName,
    TransactionType Type,
    decimal Amount,
    string CurrencyCode,
    decimal AmountInBase,
    DateTime PaidAt);
