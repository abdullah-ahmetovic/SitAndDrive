namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;

public sealed class GetRevenueReportQueryHandler(IAppDbContext db, TimeProvider clock)
    : IRequestHandler<GetRevenueReportQuery, RevenueReportDto>
{
    public async Task<RevenueReportDto> Handle(GetRevenueReportQuery request, CancellationToken ct)
    {
        // The days are BiH days: from 00:00 on the first day to 00:00 after the last day, saved moments are in UTC.
        var fromUtc = ToUtc(request.From.Date);
        var toUtc = ToUtc(request.To.Date.AddDays(1));

        var transactions = await db.Transactions
            .AsNoTracking()
            .Where(x => x.PaidAt >= fromUtc && x.PaidAt < toUtc)
            .OrderBy(x => x.PaidAt)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.PaidAt,
                x.Invoice.ReservationId,
                CarName = x.Invoice.Reservation.Car.Manufacturer.Name + " " + x.Invoice.Reservation.Car.CarModel.Name,
                x.Type,
                x.Amount,
                CurrencyCode = x.Currency.Code,
                x.AmountInBase
            })
            .ToListAsync(ct);

        var lines = transactions
            .Select(x => new RevenueReportLineDto(
                clock.ToLocal(x.PaidAt), x.ReservationId, x.CarName, x.Type, x.Amount, x.CurrencyCode, x.AmountInBase))
            .ToList();

        return new RevenueReportDto
        {
            From = request.From.Date,
            To = request.To.Date,
            CreatedAt = clock.GetLocalNow().DateTime,
            Lines = lines,
            PaymentsTotal = lines.Where(x => x.Type == TransactionType.Payment).Sum(x => x.AmountInBase),
            RefundsTotal = lines.Where(x => x.Type == TransactionType.Refund).Sum(x => x.AmountInBase)
        };
    }

    private DateTime ToUtc(DateTime localDay) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDay, DateTimeKind.Unspecified), clock.LocalTimeZone);
}
