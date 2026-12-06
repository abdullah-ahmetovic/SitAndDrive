namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public GetDashboardQueryHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        // Days and months are counted in BiH time; payments are saved in UTC and converted for the chart.
        var today = _clock.GetLocalNow().Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var chartStart = monthStart.AddMonths(-(GetDashboardQuery.RevenueMonths - 1));
        var chartStartUtc = TimeZoneInfo.ConvertTimeToUtc(chartStart, _clock.LocalTimeZone);

        var pending = await _db.Reservations
            .CountAsync(x => x.Status == ReservationStatus.Pending, ct);

        // An approved rental is out from its pickup day until the admin closes it, also after the planned
        // return day (the car has not come back yet). A customer who did not come is marked as NoShow.
        var activeRentals = await _db.Reservations
            .Where(x => x.Status == ReservationStatus.Approved && x.PlannedPickupDate <= today)
            .Select(x => new { x.CarId, CarIsActive = x.Car.Status == EntityStatus.Active })
            .ToListAsync(ct);

        var activeCars = await _db.Cars.CountAsync(x => x.Status == EntityStatus.Active, ct);

        // Utilization = rented active cars / active cars. Both numbers use the same cars, so a car that
        // was switched off during a rental cannot push the result over 100 %.
        var rentedActiveCars = activeRentals.Where(x => x.CarIsActive).Select(x => x.CarId).Distinct().Count();

        var byStatus = await _db.Reservations
            .GroupBy(x => x.Status)
            .Select(g => new StatusCountDto(g.Key, g.Count()))
            .ToListAsync(ct);

        // Every reservation status is listed, also with 0, so the chart always has the same bars.
        var reservationsByStatus = Enum.GetValues<ReservationStatus>()
            .Select(status => byStatus.FirstOrDefault(x => x.Status == status) ?? new StatusCountDto(status, 0))
            .ToList();

        // Revenue = payments minus refunds, always in KM (AmountInBase), whatever currency was paid in.
        var transactions = await _db.Transactions
            .AsNoTracking()
            .Where(x => x.PaidAt >= chartStartUtc)
            .Select(x => new { x.PaidAt, x.Type, x.AmountInBase })
            .ToListAsync(ct);

        // A payment at 00:30 on 1 March here is 23:30 on 28 February in UTC, and it belongs to March.
        var localTransactions = transactions
            .Select(t => new { PaidAt = _clock.ToLocal(t.PaidAt), t.Type, t.AmountInBase })
            .ToList();

        var revenueByMonth = Enumerable.Range(0, GetDashboardQuery.RevenueMonths)
            .Select(i => chartStart.AddMonths(i))
            .Select(month => new MonthRevenueDto(
                month.Year,
                month.Month,
                localTransactions
                    .Where(t => t.PaidAt.Year == month.Year && t.PaidAt.Month == month.Month)
                    .Sum(t => t.Type == TransactionType.Refund ? -t.AmountInBase : t.AmountInBase)))
            .ToList();

        var reviews = await _db.CarReviews
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Average = g.Average(r => (decimal)r.Rating) })
            .FirstOrDefaultAsync(ct);

        var topCars = await _db.Reservations
            .Where(x => x.Status == ReservationStatus.Completed)
            .GroupBy(x => new { x.CarId, Manufacturer = x.Car.Manufacturer.Name, Model = x.Car.CarModel.Name, x.Car.LicensePlate })
            .Select(g => new
            {
                g.Key.CarId,
                CarName = g.Key.Manufacturer + " " + g.Key.Model,
                g.Key.LicensePlate,
                Rentals = g.Count(),
                Revenue = g.Sum(x => x.Invoice != null ? x.Invoice.TotalPrice : 0m)
            })
            .OrderByDescending(x => x.Rentals)
            .ThenByDescending(x => x.Revenue)
            .Take(GetDashboardQuery.TopCarsCount)
            .ToListAsync(ct);

        // The latest payments and refunds, newest first ("Recent Transaction" on the Karent admin page).
        var recentTransactions = await _db.Transactions
            .AsNoTracking()
            .OrderByDescending(x => x.PaidAt)
            .ThenByDescending(x => x.Id)
            .Take(GetDashboardQuery.RecentTransactionsCount)
            .Select(x => new RecentTransactionDto(
                x.Id,
                x.Invoice.ReservationId,
                x.Invoice.Reservation.Car.Manufacturer.Name + " " + x.Invoice.Reservation.Car.CarModel.Name,
                x.Type,
                x.Amount,
                x.Currency.Code,
                x.AmountInBase,
                x.PaidAt))
            .ToListAsync(ct);

        return new DashboardDto
        {
            PendingReservations = pending,
            ActiveRentals = activeRentals.Count,
            ActiveCars = activeCars,
            FleetUtilizationPercent = activeCars == 0
                ? 0
                : Math.Round(100m * rentedActiveCars / activeCars, 1, MidpointRounding.AwayFromZero),
            RevenueThisMonth = revenueByMonth.Last().Amount,
            AverageRating = reviews is null ? null : Math.Round(reviews.Average, 1, MidpointRounding.AwayFromZero),
            ReviewCount = reviews?.Count ?? 0,
            ReservationsByStatus = reservationsByStatus,
            RevenueByMonth = revenueByMonth,
            TopCars = topCars.Select(x => new TopCarDto(x.CarId, x.CarName, x.LicensePlate, x.Rentals, x.Revenue)).ToList(),
            RecentTransactions = recentTransactions
        };
    }
}
