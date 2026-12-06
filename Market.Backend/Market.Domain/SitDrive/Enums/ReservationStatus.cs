namespace Market.Domain.SitDrive.Enums;

public enum ReservationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
    Completed = 4,
    /// <summary>Approved, but the customer did not come for the car. Closed without an invoice.</summary>
    NoShow = 5
}
