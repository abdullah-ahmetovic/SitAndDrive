using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;

public sealed class CloseReservationCommandValidator
    : AbstractValidator<CloseReservationCommand>
{
    public CloseReservationCommandValidator(TimeProvider clock)
    {
        var today = clock.GetLocalNow().Date; // the calendar day in BiH

        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Data.ReturnedDate)
            .LessThanOrEqualTo(today).WithMessage("Datum povratka ne može biti u budućnosti.");

        RuleFor(x => x.Data.Discount)
            .GreaterThanOrEqualTo(0m).WithMessage("Popust ne može biti negativan.")
            .PrecisionScale(Car.Constraints.DailyPricePrecision, Car.Constraints.DailyPriceScale, true)
            .WithMessage($"Popust može imati najviše {Car.Constraints.DailyPriceScale} decimale.");
    }
}
