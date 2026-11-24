namespace Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;

/// <summary>
/// Chooses the currency the customer pays the invoice in (e.g. "EUR"). Allowed only before the payment.
/// </summary>
public sealed record ChangeInvoiceCurrencyCommand(int ReservationId, string CurrencyCode) : IRequest;

public sealed record ChangeInvoiceCurrencyRequestDto(string CurrencyCode);
