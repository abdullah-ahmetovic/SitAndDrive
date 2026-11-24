namespace Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;

/// <summary>
/// The admin records the payment of the whole invoice at the counter, in the currency chosen on the invoice.
/// </summary>
public sealed record PayInvoiceCommand(int ReservationId, PayInvoiceRequestDto Data) : IRequest<int>;

public sealed record PayInvoiceRequestDto(PaymentMethod PaymentMethod, long? ApprovalNumber);
