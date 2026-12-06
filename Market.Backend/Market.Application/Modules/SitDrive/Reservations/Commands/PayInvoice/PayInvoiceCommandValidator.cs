namespace Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;

public sealed class PayInvoiceCommandValidator : AbstractValidator<PayInvoiceCommand>
{
    public PayInvoiceCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        // At the counter the customer pays in cash or by card.
        RuleFor(x => x.Data.PaymentMethod)
            .Must(x => x is PaymentMethod.Cash or PaymentMethod.Card)
            .WithMessage("Način plaćanja mora biti gotovina ili kartica.");

        RuleFor(x => x.Data.ApprovalNumber)
            .NotNull().WithMessage("Broj odobrenja je obavezan za plaćanje karticom.")
            .GreaterThan(0).WithMessage("Broj odobrenja mora biti pozitivan broj.")
            .When(x => x.Data.PaymentMethod == PaymentMethod.Card);

        RuleFor(x => x.Data.ExpectedAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Iznos za plaćanje ne može biti negativan.");

        RuleFor(x => x.Data.ExpectedCurrencyCode)
            .NotEmpty().WithMessage("Valuta plaćanja je obavezna.");

        RuleFor(x => x.Data.ApprovalNumber)
            .Null().WithMessage("Plaćanje gotovinom nema broj odobrenja.")
            .When(x => x.Data.PaymentMethod == PaymentMethod.Cash);
    }
}
