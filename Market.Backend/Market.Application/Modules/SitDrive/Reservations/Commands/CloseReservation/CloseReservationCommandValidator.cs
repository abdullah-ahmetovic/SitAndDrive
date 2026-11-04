using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;

public sealed class CloseReservationCommandValidator
    : AbstractValidator<CloseReservationCommand>
{
    public CloseReservationCommandValidator(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;

        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Data.ReturnedDate)
            .LessThanOrEqualTo(today).WithMessage("Return date cannot be in the future.");

        RuleFor(x => x.Data.Discount)
            .GreaterThanOrEqualTo(0m).WithMessage("Discount cannot be negative.")
            .PrecisionScale(Car.Constraints.DailyPricePrecision, Car.Constraints.DailyPriceScale, true)
            .WithMessage($"Discount can have at most {Car.Constraints.DailyPriceScale} decimal places.");
    }
}
