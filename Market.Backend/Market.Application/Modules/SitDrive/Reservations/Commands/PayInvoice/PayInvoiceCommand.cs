namespace Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;

/// <summary>
/// The admin records the payment of the whole invoice at the counter, in the currency chosen on the invoice.
/// </summary>
public sealed record PayInvoiceCommand(int ReservationId, PayInvoiceRequestDto Data) : IRequest<int>;

/// <param name="ExpectedAmount">The amount the administrator saw and confirmed, in <paramref name="ExpectedCurrencyCode"/>.</param>
/// <param name="ExpectedCurrencyCode">The invoice currency the administrator saw, e.g. "EUR".</param>
public sealed record PayInvoiceRequestDto(
    PaymentMethod PaymentMethod,
    long? ApprovalNumber,
    decimal ExpectedAmount,
    string ExpectedCurrencyCode);
