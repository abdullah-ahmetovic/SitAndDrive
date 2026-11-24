using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed record GetReservationsQuery(
    PageRequest Paging,
    ReservationStatus? Status,
    string? Search,
    DateTime? PickupFrom,
    DateTime? PickupTo
) : IRequest<PageResult<ReservationListItemDto>>;
