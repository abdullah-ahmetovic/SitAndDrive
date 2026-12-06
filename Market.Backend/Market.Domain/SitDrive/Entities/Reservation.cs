using Market.Domain.Common;
using Market.Domain.SitDrive.Enums;

namespace Market.Domain.SitDrive.Entities;

public sealed class Reservation : BaseEntity, ITenant, IVersioned
{
    public int FirmId { get; set; }

    public int CarId { get; set; }
    public Car Car { get; set; } = default!;

    public DateTime ReservationDate { get; set; }
    public DateTime PlannedPickupDate { get; set; }

    public int DaysCount { get; set; }

    /// <summary>
    /// The car's daily price when the reservation was made. The invoice uses this price,
    /// so a later change of the car's price does not change what the customer agreed to.
    /// </summary>
    public decimal DailyPrice { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime? ApprovedAtUtc { get; set; }
    public int? ApprovedByEmployeeId { get; set; }
    public Employee? ApprovedByEmployee { get; set; }

    public DateTime? RejectedAtUtc { get; set; }
    public int? RejectedByEmployeeId { get; set; }
    public Employee? RejectedByEmployee { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public bool IsLateCancellation { get; set; }

    /// <summary>The day the car really came back, saved when the rental is closed (it can differ from the planned return).</summary>
    public DateTime? ActualReturnDate { get; set; }

    /// <summary>When the admin marked the approved reservation as not picked up.</summary>
    public DateTime? NoShowAtUtc { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = default!;

    // 1:1 Invoice
    public Invoice? Invoice { get; set; }

    // 1:1 CarReview
    public CarReview? Review { get; set; }

    public int Version { get; set; }
}