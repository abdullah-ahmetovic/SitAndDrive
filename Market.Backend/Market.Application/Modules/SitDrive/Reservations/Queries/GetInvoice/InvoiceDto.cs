namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

public sealed class InvoiceDto
{
    public int Id { get; init; }
    public int ReservationId { get; init; }

    public string CarName { get; init; } = default!;
    public string LicensePlate { get; init; } = default!;
    public string CustomerName { get; init; } = default!;

    public DateTime PickupDate { get; init; }
    public int DaysUsed { get; init; }

    public decimal BasePrice { get; init; }
    public decimal Discount { get; init; }
    public decimal TotalPrice { get; init; }

    public DateTime IssuedAt { get; init; }
}
