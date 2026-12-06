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
    /// <summary>The planned return day.</summary>
    public DateTime ReturnDate { get; init; }
    /// <summary>The day the car really came back; empty until the rental is closed.</summary>
    public DateTime? ActualReturnDate { get; init; }
    public int DaysCount { get; init; }

    public ReservationStatus Status { get; init; }

    public bool IsReviewed { get; init; }

    public DateTime? CancelledAtUtc { get; init; }
    public bool IsLateCancellation { get; init; }
}
