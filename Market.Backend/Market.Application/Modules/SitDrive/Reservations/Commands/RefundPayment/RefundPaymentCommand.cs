namespace Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;

/// <summary>
/// The admin returns all or part of the invoice payment, in the currency the customer paid in.
/// </summary>
public sealed record RefundPaymentCommand(int ReservationId, RefundPaymentRequestDto Data) : IRequest<int>;

/// <param name="Amount">Amount to return, in the payment currency.</param>
/// <param name="Reason">Why the money is returned, e.g. "Auto vraceno ranije".</param>
public sealed record RefundPaymentRequestDto(decimal Amount, string Reason);
