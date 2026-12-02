namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryValidator
    : AbstractValidator<GetCarAvailabilityQuery>
{
    public GetCarAvailabilityQueryValidator(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;

        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.From)
            .GreaterThanOrEqualTo(today).WithMessage("Datum preuzimanja ne može biti u prošlosti.");

        RuleFor(x => x.To)
            .GreaterThan(x => x.From).WithMessage("Datum povratka mora biti poslije datuma preuzimanja.");
    }
}
