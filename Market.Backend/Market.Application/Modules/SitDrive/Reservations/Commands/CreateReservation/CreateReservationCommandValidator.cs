namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    /// <summary>A pending reservation holds the car, so it cannot be made for years ahead.</summary>
    public const int MaxDaysAhead = 365;

    public CreateReservationCommandValidator(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.PickupDate)
            .GreaterThanOrEqualTo(today).WithMessage("Datum preuzimanja ne može biti u prošlosti.")
            .LessThanOrEqualTo(today.AddDays(MaxDaysAhead))
            .WithMessage($"Rezervacija je moguća najviše {MaxDaysAhead} dana unaprijed.");

        // Whole days are rented, so the return date must be at least one day later.
        RuleFor(x => x.ReturnDate)
            .Must((command, returnDate) => returnDate.Date > command.PickupDate.Date)
            .WithMessage("Datum povratka mora biti poslije datuma preuzimanja.");
    }
}
