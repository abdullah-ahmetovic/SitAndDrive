namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    /// <summary>A pending reservation holds the car, so it cannot be made for years ahead.</summary>
    public const int MaxDaysAhead = 365;

    /// <summary>
    /// The admin approves a reservation before pickup and the customer can cancel it until the pickup day
    /// starts, so the earliest pickup is tomorrow. A reservation for today could not be cancelled at all.
    /// </summary>
    public const int MinDaysAhead = 1;

    public CreateReservationCommandValidator(TimeProvider clock)
    {
        // The calendar day in BiH, not in UTC.
        var today = clock.GetLocalNow().Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.PickupDate)
            .GreaterThanOrEqualTo(today.AddDays(MinDaysAhead)).WithMessage("Preuzimanje je moguće najranije sutra.")
            .LessThanOrEqualTo(today.AddDays(MaxDaysAhead))
            .WithMessage($"Rezervacija je moguća najviše {MaxDaysAhead} dana unaprijed.");

        // Whole days are rented, so the return date must be at least one day later.
        RuleFor(x => x.ReturnDate)
            .Must((command, returnDate) => returnDate.Date > command.PickupDate.Date)
            .WithMessage("Datum povratka mora biti poslije datuma preuzimanja.");
    }
}
