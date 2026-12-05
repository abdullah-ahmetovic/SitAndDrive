namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;

/// <summary>
/// Payments and refunds between two days in BiH time, both days included. Amounts are in KM.
/// </summary>
public sealed record GetRevenueReportQuery(DateTime From, DateTime To) : IRequest<RevenueReportDto>
{
    /// <summary>The longest period one report may cover, so the PDF stays readable.</summary>
    public const int MaxDays = 366;
}
