using Market.Domain.Entities.Finance;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;

public sealed class ChangeInvoiceCurrencyCommandValidator : AbstractValidator<ChangeInvoiceCurrencyCommand>
{
    public ChangeInvoiceCurrencyCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        RuleFor(x => x.CurrencyCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Valuta je obavezna.")
            .Length(CurrencyEntity.Constraints.CodeLength).WithMessage("Oznaka valute mora imati tačno 3 slova (npr. EUR).");
    }
}
