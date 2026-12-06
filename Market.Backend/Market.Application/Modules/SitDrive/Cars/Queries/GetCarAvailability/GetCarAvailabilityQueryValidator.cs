using Market.Application.Modules.SitDrive.Reservations;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryValidator
    : AbstractValidator<GetCarAvailabilityQuery>
{
    public GetCarAvailabilityQueryValidator(TimeProvider clock)
    {
        // The calendar day in BiH, not in UTC.
        var today = clock.GetLocalNow().Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        // The same period rules as the reservation, so a free answer can always be booked.
        RuleFor(x => x.From).ValidPickupDay(today);
        RuleFor(x => x.To).ReturnDayAfter(x => x.From);
    }
}
