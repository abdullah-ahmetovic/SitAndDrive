namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

public sealed record GetInvoiceQuery(int ReservationId) : IRequest<InvoiceDto>;
