using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed class ReservationListItemDto
{
    public int Id { get; init; }

    public int CarId { get; init; }
    public string CarName { get; init; } = default!;
    public string LicensePlate { get; init; } = default!;

    public string CustomerName { get; init; } = default!;

    public DateTime ReservationDate { get; init; }
    public DateTime PickupDate { get; init; }
    public DateTime ReturnDate { get; init; }
    public int DaysCount { get; init; }

    public ReservationStatus Status { get; init; }

    public bool IsReviewed { get; init; }

    public DateTime? CancelledAtUtc { get; init; }
    public bool? IsAdvanceRefundable { get; init; }

    /// <summary>What the customer would get by cancelling now. Filled for the customer list only.</summary>
    public bool AdvanceRefundableIfCancelledNow { get; init; }
}
