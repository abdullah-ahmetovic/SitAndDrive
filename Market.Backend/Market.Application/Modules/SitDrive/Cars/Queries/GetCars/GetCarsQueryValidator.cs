namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCars;

public sealed class GetCarsQueryValidator
    : AbstractValidator<GetCarsQuery>
{
    public GetCarsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        // The availability filter needs a whole period, so the two dates come together.
        RuleFor(x => x.AvailableFrom)
            .NotNull().WithMessage("Pickup date is required when a return date is set.")
            .When(x => x.AvailableTo.HasValue);

        RuleFor(x => x.AvailableTo)
            .NotNull().WithMessage("Return date is required when a pickup date is set.")
            .When(x => x.AvailableFrom.HasValue);

        RuleFor(x => x.AvailableTo)
            .GreaterThan(x => x.AvailableFrom!.Value).WithMessage("Return date must be after the pickup date.")
            .When(x => x.AvailableFrom.HasValue && x.AvailableTo.HasValue);
    }
}
