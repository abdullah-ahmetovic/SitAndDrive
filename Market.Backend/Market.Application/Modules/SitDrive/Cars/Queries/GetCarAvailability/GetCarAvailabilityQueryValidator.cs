using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryValidator
    : AbstractValidator<GetCarAvailabilityQuery>
{
    public GetCarAvailabilityQueryValidator(TimeProvider clock)
    {
        // The calendar day in BiH, not in UTC.
        var today = clock.GetLocalNow().Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        // The same earliest pickup as for a reservation, so a free answer can always be booked.
        RuleFor(x => x.From)
            .GreaterThanOrEqualTo(today.AddDays(CreateReservationCommandValidator.MinDaysAhead))
            .WithMessage("Preuzimanje je moguće najranije sutra.");

        RuleFor(x => x.To)
            .GreaterThan(x => x.From).WithMessage("Datum povratka mora biti poslije datuma preuzimanja.");
    }
}
