using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed record GetReservationsQuery(
    PageRequest Paging,
    ReservationStatus? Status,
    string? Search,
    DateTime? PickupFrom,
    DateTime? PickupTo,
    string? SortBy = null,
    bool SortDescending = false
) : IRequest<PageResult<ReservationListItemDto>>
{
    /// <summary>Columns the reservation table can be sorted by (the same names as the table columns).</summary>
    public static readonly string[] SortColumns = ["id", "car", "customer", "pickup", "return", "days", "status"];
}
