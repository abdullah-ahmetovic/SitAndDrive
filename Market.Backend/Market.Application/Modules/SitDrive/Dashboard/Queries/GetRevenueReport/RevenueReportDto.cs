namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;

public sealed class RevenueReportDto
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }

    /// <summary>When the report was made, in BiH time.</summary>
    public DateTime CreatedAt { get; init; }

    public List<RevenueReportLineDto> Lines { get; init; } = [];
    public decimal PaymentsTotal { get; init; }
    public decimal RefundsTotal { get; init; }

    /// <summary>Payments minus refunds.</summary>
    public decimal NetRevenue => PaymentsTotal - RefundsTotal;
}

/// <summary>One payment or refund; <c>PaidAt</c> is in BiH time, <c>AmountInBase</c> in KM.</summary>
public sealed record RevenueReportLineDto(
    DateTime PaidAt,
    int ReservationId,
    string CarName,
    TransactionType Type,
    decimal Amount,
    string CurrencyCode,
    decimal AmountInBase);
