namespace Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;

public sealed class CloseReservationRequestDto
{
    public DateTime ReturnedDate { get; init; }

    /// <summary>Discount amount in KM.</summary>
    public decimal Discount { get; init; }
}
