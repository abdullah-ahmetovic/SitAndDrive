using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;

public sealed class CreateCarCommandValidator
    : AbstractValidator<CreateCarCommand>
{
    public CreateCarCommandValidator(TimeProvider clock)
    {
        // Next year is allowed because new model years go on sale early.
        var maxYear = clock.GetUtcNow().Year + 1;

        RuleFor(x => x.Data.FirmId).GreaterThan(0);
        RuleFor(x => x.Data.ManufacturerId).GreaterThan(0);
        RuleFor(x => x.Data.BranchId).GreaterThan(0);
        RuleFor(x => x.Data.CarModelId).GreaterThan(0);

        RuleFor(x => x.Data.LicensePlate)
            .NotEmpty().WithMessage("Registarska oznaka je obavezna.")
            .MaximumLength(Car.Constraints.LicensePlateMaxLength).WithMessage($"Registarska oznaka može imati najviše {Car.Constraints.LicensePlateMaxLength} znakova.");

        RuleFor(x => x.Data.Vin)
            .NotEmpty().WithMessage("VIN je obavezan.")
            .MaximumLength(Car.Constraints.VinMaxLength).WithMessage($"VIN može imati najviše {Car.Constraints.VinMaxLength} znakova.");

        RuleFor(x => x.Data.Color)
            .NotEmpty().WithMessage("Boja je obavezna.")
            .MaximumLength(Car.Constraints.ColorMaxLength).WithMessage($"Boja može imati najviše {Car.Constraints.ColorMaxLength} znakova.");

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
