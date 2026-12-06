using System.Linq.Expressions;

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

        var dtoQuery = Sort(query, request.SortBy, request.SortDescending)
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
                ActualReturnDate = x.ActualReturnDate,
                DaysCount = x.DaysCount,
                Status = x.Status,
                IsReviewed = x.Review != null,
                CancelledAtUtc = x.CancelledAtUtc,
                IsLateCancellation = x.IsLateCancellation
            });

        return await PageResult<ReservationListItemDto>.FromQueryableAsync(dtoQuery, request.Paging, ct);
    }

    /// <summary>Sorts by the clicked column on the server; Id keeps the order stable. Default: newest first.</summary>
    private static IQueryable<Reservation> Sort(IQueryable<Reservation> query, string? sortBy, bool descending) => sortBy switch
    {
        "id" => By(query, x => x.Id, descending),
        "car" => By(query, x => x.Car.Manufacturer.Name + " " + x.Car.CarModel.Name, descending),
        "customer" => By(query, x => x.Customer.Person.FirstName + " " + x.Customer.Person.LastName, descending),
        "pickup" => By(query, x => x.PlannedPickupDate, descending),
        "return" => By(query, x => x.PlannedPickupDate.AddDays(x.DaysCount), descending),
        "days" => By(query, x => x.DaysCount, descending),
        "status" => By(query, x => x.Status, descending),
        _ => query.OrderByDescending(x => x.Id)
    };

    private static IQueryable<Reservation> By<TKey>(IQueryable<Reservation> query, Expression<Func<Reservation, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key).ThenBy(x => x.Id) : query.OrderBy(key).ThenBy(x => x.Id);
}
