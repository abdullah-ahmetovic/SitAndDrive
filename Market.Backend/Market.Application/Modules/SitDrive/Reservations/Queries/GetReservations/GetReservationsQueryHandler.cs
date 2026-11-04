namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed class GetReservationsQueryHandler
    : IRequestHandler<GetReservationsQuery, PageResult<ReservationListItemDto>>
{
    private readonly IAppDbContext _db;

    public GetReservationsQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<PageResult<ReservationListItemDto>> Handle(GetReservationsQuery request, CancellationToken ct)
    {
        var query = _db.Reservations.AsNoTracking();

        if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();

            query = query.Where(x =>
                x.Car.LicensePlate.Contains(search)
                || x.Customer.Person.FirstName.Contains(search)
                || x.Customer.Person.LastName.Contains(search));
        }

        if (request.PickupFrom.HasValue)
            query = query.Where(x => x.PlannedPickupDate >= request.PickupFrom.Value);

        if (request.PickupTo.HasValue)
            query = query.Where(x => x.PlannedPickupDate <= request.PickupTo.Value);

        var dtoQuery = query
            .OrderByDescending(x => x.Id)
            .Select(x => new ReservationListItemDto
            {
                Id = x.Id,
                CarId = x.CarId,
                CarName = x.Car.Manufacturer.Name + " " + x.Car.CarModel.Name,
                LicensePlate = x.Car.LicensePlate,
                CustomerName = x.Customer.Person.FirstName + " " + x.Customer.Person.LastName,
                ReservationDate = x.ReservationDate,
                PickupDate = x.PlannedPickupDate,
                ReturnDate = x.PlannedPickupDate.AddDays(x.DaysCount),
                DaysCount = x.DaysCount,
                Status = x.Status,
                IsReviewed = x.Review != null,
                CancelledAtUtc = x.CancelledAtUtc,
                IsAdvanceRefundable = x.IsAdvanceRefundable
            });

        return await PageResult<ReservationListItemDto>.FromQueryableAsync(dtoQuery, request.Paging, ct);
    }
}
