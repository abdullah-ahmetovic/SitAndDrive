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
            .NotEmpty().WithMessage("License plate cannot be empty.")
            .MaximumLength(Car.Constraints.LicensePlateMaxLength).WithMessage($"License plate can be at most {Car.Constraints.LicensePlateMaxLength} characters long.")
            .When(x => x.Data.LicensePlate is not null);

        RuleFor(x => x.Data.Vin)
            .NotEmpty().WithMessage("VIN cannot be empty.")
            .MaximumLength(Car.Constraints.VinMaxLength).WithMessage($"VIN can be at most {Car.Constraints.VinMaxLength} characters long.")
            .When(x => x.Data.Vin is not null);

        RuleFor(x => x.Data.Color)
            .NotEmpty().WithMessage("Color cannot be empty.")
            .MaximumLength(Car.Constraints.ColorMaxLength).WithMessage($"Color can be at most {Car.Constraints.ColorMaxLength} characters long.")
            .When(x => x.Data.Color is not null);

        RuleFor(x => x.Data.Transmission).IsInEnum();
        RuleFor(x => x.Data.Status).IsInEnum();

        RuleFor(x => x.Data.Year)
            .InclusiveBetween(Car.Constraints.MinYear, maxYear).WithMessage($"Year must be between {Car.Constraints.MinYear} and {maxYear}.");

        RuleFor(x => x.Data.PowerKw)
            .GreaterThan(0d).WithMessage("Power must be greater than 0.");

        // Zero is valid for electric cars.
        RuleFor(x => x.Data.FuelConsumption)
            .GreaterThanOrEqualTo(0d).WithMessage("Fuel consumption cannot be negative.");

        RuleFor(x => x.Data.DailyPrice)
            .GreaterThan(0m).WithMessage("Daily price must be greater than 0.")
            .PrecisionScale(Car.Constraints.DailyPricePrecision, Car.Constraints.DailyPriceScale, true).WithMessage($"Daily price can have at most {Car.Constraints.DailyPriceScale} decimal places.");
    }
}
