namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCars;

public sealed class GetCarsQueryValidator
    : AbstractValidator<GetCarsQuery>
{
    public GetCarsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.SortBy)
            .Must(column => GetCarsQuery.SortColumns.Contains(column))
            .WithMessage("Kolona za sortiranje nije podržana.")
            .When(x => !string.IsNullOrEmpty(x.SortBy));

        // The availability filter needs a whole period, so the two dates come together.
        RuleFor(x => x.AvailableFrom)
            .NotNull().WithMessage("Datum preuzimanja je obavezan kada je unesen datum povratka.")
            .When(x => x.AvailableTo.HasValue);

        RuleFor(x => x.AvailableTo)
            .NotNull().WithMessage("Datum povratka je obavezan kada je unesen datum preuzimanja.")
            .When(x => x.AvailableFrom.HasValue);

        RuleFor(x => x.AvailableTo)
            .GreaterThan(x => x.AvailableFrom!.Value).WithMessage("Datum povratka mora biti poslije datuma preuzimanja.")
            .When(x => x.AvailableFrom.HasValue && x.AvailableTo.HasValue);
    }
}
