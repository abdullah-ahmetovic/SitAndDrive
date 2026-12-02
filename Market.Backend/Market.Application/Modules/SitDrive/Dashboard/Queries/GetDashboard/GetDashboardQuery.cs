namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;

/// <summary>
/// Numbers and chart data for the admin dashboard. Amounts are in KM, the base currency.
/// </summary>
public sealed record GetDashboardQuery : IRequest<DashboardDto>
{
    /// <summary>How many months the revenue chart shows, the current month included.</summary>
    public const int RevenueMonths = 6;

    /// <summary>How many cars the "most rented" list shows.</summary>
    public const int TopCarsCount = 5;

    /// <summary>How many of the latest payments and refunds the dashboard lists.</summary>
    public const int RecentTransactionsCount = 5;
}
