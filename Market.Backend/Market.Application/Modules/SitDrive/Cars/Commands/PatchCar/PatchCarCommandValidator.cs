using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Cars.Commands.PatchCar;

public sealed class PatchCarCommandValidator
    : AbstractValidator<PatchCarCommand>
{
    public PatchCarCommandValidator(TimeProvider clock)
    {
        // Next year is allowed because new model years go on sale early.
        var maxYear = clock.GetUtcNow().Year + 1;

        RuleFor(x => x.Id).GreaterThan(0);

        // In a patch every field is optional. Comparison rules already treat null as valid,
        // so they only check the fields the client sent.
        RuleFor(x => x.Data.ManufacturerId).GreaterThan(0);
        RuleFor(x => x.Data.BranchId).GreaterThan(0);
        RuleFor(x => x.Data.CarModelId).GreaterThan(0);

        // NotEmpty fails on null, so these rules need an explicit When.
        RuleFor(x => x.Data.LicensePlate)
            .NotEmpty().WithMessage("Registarska oznaka ne smije biti prazna.")
            .MaximumLength(Car.Constraints.LicensePlateMaxLength).WithMessage($"Registarska oznaka može imati najviše {Car.Constraints.LicensePlateMaxLength} znakova.")
            .When(x => x.Data.LicensePlate is not null);

        RuleFor(x => x.Data.Vin)
            .NotEmpty().WithMessage("VIN ne smije biti prazan.")
            .MaximumLength(Car.Constraints.VinMaxLength).WithMessage($"VIN može imati najviše {Car.Constraints.VinMaxLength} znakova.")
            .When(x => x.Data.Vin is not null);

        RuleFor(x => x.Data.Color)
            .NotEmpty().WithMessage("Boja ne smije biti prazna.")
            .MaximumLength(Car.Constraints.ColorMaxLength).WithMessage($"Boja može imati najviše {Car.Constraints.ColorMaxLength} znakova.")
            .When(x => x.Data.Color is not null);

        RuleFor(x => x.Data.Transmission).IsInEnum();
        RuleFor(x => x.Data.Status).IsInEnum();

        RuleFor(x => x.Data.Year)
            .InclusiveBetween(Car.Constraints.MinYear, maxYear).WithMessage($"Godište mora biti između {Car.Constraints.MinYear} i {maxYear}.");

        RuleFor(x => x.Data.PowerKw)
            .GreaterThan(0d).WithMessage("Snaga mora biti veća od 0.");

        // Zero is valid for electric cars.
        RuleFor(x => x.Data.FuelConsumption)
            .GreaterThanOrEqualTo(0d).WithMessage("Potrošnja goriva ne može biti negativna.");

        RuleFor(x => x.Data.DailyPrice)
            .GreaterThan(0m).WithMessage("Cijena po danu mora biti veća od 0.")
            .PrecisionScale(Car.Constraints.DailyPricePrecision, Car.Constraints.DailyPriceScale, true).WithMessage($"Cijena po danu može imati najviše {Car.Constraints.DailyPriceScale} decimale.");
    }
}
