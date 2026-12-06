namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    public CreateReservationCommandValidator(TimeProvider clock)
    {
        // The calendar day in BiH, not in UTC.
        var today = clock.GetLocalNow().Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        // The same period rules as the car search and the availability check.
        RuleFor(x => x.PickupDate).ValidPickupDay(today);
        RuleFor(x => x.ReturnDate).ReturnDayAfter(x => x.PickupDate);
    }
}
