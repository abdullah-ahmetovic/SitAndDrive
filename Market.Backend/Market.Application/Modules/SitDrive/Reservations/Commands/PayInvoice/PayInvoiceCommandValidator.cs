namespace Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;

public sealed class PayInvoiceCommandValidator : AbstractValidator<PayInvoiceCommand>
{
    public PayInvoiceCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        // At the counter the customer pays in cash or by card.
        RuleFor(x => x.Data.PaymentMethod)
            .Must(x => x is PaymentMethod.Cash or PaymentMethod.Card)
            .WithMessage("Payment method must be cash or card.");

        RuleFor(x => x.Data.ApprovalNumber)
            .NotNull().WithMessage("Approval number is required for a card payment.")
            .GreaterThan(0).WithMessage("Approval number must be a positive number.")
            .When(x => x.Data.PaymentMethod == PaymentMethod.Card);

        RuleFor(x => x.Data.ApprovalNumber)
            .Null().WithMessage("A cash payment has no approval number.")
            .When(x => x.Data.PaymentMethod == PaymentMethod.Cash);
    }
}
