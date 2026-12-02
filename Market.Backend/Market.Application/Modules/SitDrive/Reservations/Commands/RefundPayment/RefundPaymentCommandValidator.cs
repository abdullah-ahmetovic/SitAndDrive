namespace Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;

public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        RuleFor(x => x.Data.Amount)
            .GreaterThan(0).WithMessage("Iznos povrata mora biti veći od 0.")
            .PrecisionScale(Transaction.Constraints.AmountPrecision, Transaction.Constraints.AmountScale, true)
            .WithMessage($"Iznos povrata može imati najviše {Transaction.Constraints.AmountScale} decimale.");

        RuleFor(x => x.Data.Reason)
            .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Razlog je obavezan.")
            .MaximumLength(Transaction.Constraints.ReasonMaxLength)
            .WithMessage($"Razlog može imati najviše {Transaction.Constraints.ReasonMaxLength} znakova.");
    }
}
