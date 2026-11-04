using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;

public sealed class GetMyReservationsQueryHandler
    : IRequestHandler<GetMyReservationsQuery, PageResult<ReservationListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public GetMyReservationsQueryHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<PageResult<ReservationListItemDto>> Handle(GetMyReservationsQuery request, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        var dtoQuery = _db.Reservations
            .AsNoTracking()
            .Where(x => x.Customer.PersonId == _currentUser.UserId)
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
                IsAdvanceRefundable = x.IsAdvanceRefundable,
                AdvanceRefundableIfCancelledNow = _db.ApplicationSettings
                    .Where(s => s.FirmId == x.FirmId)
                    .Any(s => x.PlannedPickupDate.AddHours(-s.CancellationHoursBeforePickup) >= now)
            });

        return await PageResult<ReservationListItemDto>.FromQueryableAsync(dtoQuery, request.Paging, ct);
    }
}
