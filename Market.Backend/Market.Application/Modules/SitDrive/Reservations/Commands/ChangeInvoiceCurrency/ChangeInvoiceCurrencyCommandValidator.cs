using Market.Domain.Entities.Finance;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;

public sealed class ChangeInvoiceCurrencyCommandValidator : AbstractValidator<ChangeInvoiceCurrencyCommand>
{
    public ChangeInvoiceCurrencyCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        RuleFor(x => x.CurrencyCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(CurrencyEntity.Constraints.CodeLength).WithMessage("Currency code must have exactly 3 letters, e.g. EUR.");
    }
}
