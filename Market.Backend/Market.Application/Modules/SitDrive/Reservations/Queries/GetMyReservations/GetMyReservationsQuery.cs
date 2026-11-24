using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;

public sealed record GetMyReservationsQuery(PageRequest Paging)
    : IRequest<PageResult<ReservationListItemDto>>;
