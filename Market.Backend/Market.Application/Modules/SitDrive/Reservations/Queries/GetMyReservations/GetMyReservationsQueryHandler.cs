using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;

public sealed class GetMyReservationsQueryHandler
    : IRequestHandler<GetMyReservationsQuery, PageResult<ReservationListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;

    public GetMyReservationsQueryHandler(IAppDbContext db, IAppCurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<PageResult<ReservationListItemDto>> Handle(GetMyReservationsQuery request, CancellationToken ct)
    {
        var dtoQuery = _db.Reservations
            .AsNoTracking()
            .Where(x => x.Customer.PersonId == _currentUser.UserId)
            .Where(x => request.Status == null || x.Status == request.Status)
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
                ActualReturnDate = x.ActualReturnDate,
                DaysCount = x.DaysCount,
                Status = x.Status,
                IsReviewed = x.Review != null,
                CancelledAtUtc = x.CancelledAtUtc,
                IsLateCancellation = x.IsLateCancellation
            });

        return await PageResult<ReservationListItemDto>.FromQueryableAsync(dtoQuery, request.Paging, ct);
    }
}
