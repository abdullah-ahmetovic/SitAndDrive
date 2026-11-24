namespace Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;

public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        RuleFor(x => x.Data.Amount)
            .GreaterThan(0).WithMessage("Refund amount must be greater than 0.")
            .PrecisionScale(Transaction.Constraints.AmountPrecision, Transaction.Constraints.AmountScale, true)
            .WithMessage($"Refund amount can have at most {Transaction.Constraints.AmountScale} decimal places.");

        RuleFor(x => x.Data.Reason)
            .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Reason is required.")
            .MaximumLength(Transaction.Constraints.ReasonMaxLength)
            .WithMessage($"Reason can have at most {Transaction.Constraints.ReasonMaxLength} characters.");
    }
}
