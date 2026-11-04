namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryValidator
    : AbstractValidator<GetCarAvailabilityQuery>
{
    public GetCarAvailabilityQueryValidator(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.From)
            .GreaterThanOrEqualTo(today).WithMessage("Pickup date cannot be in the past.");

        RuleFor(x => x.To)
            .GreaterThan(x => x.From).WithMessage("Return date must be after the pickup date.");
    }
}
