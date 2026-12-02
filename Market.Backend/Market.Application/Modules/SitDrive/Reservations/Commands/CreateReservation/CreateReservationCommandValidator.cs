namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    public CreateReservationCommandValidator(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.PickupDate)
            .GreaterThanOrEqualTo(today).WithMessage("Datum preuzimanja ne može biti u prošlosti.");

        // Whole days are rented, so the return date must be at least one day later.
        RuleFor(x => x.ReturnDate)
            .Must((command, returnDate) => returnDate.Date > command.PickupDate.Date)
            .WithMessage("Datum povratka mora biti poslije datuma preuzimanja.");
    }
}
