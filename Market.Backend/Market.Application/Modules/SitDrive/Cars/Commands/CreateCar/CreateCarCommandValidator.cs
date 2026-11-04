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
            .NotEmpty().WithMessage("License plate is required.")
            .MaximumLength(Car.Constraints.LicensePlateMaxLength).WithMessage($"License plate can be at most {Car.Constraints.LicensePlateMaxLength} characters long.");

        RuleFor(x => x.Data.Vin)
            .NotEmpty().WithMessage("VIN is required.")
            .MaximumLength(Car.Constraints.VinMaxLength).WithMessage($"VIN can be at most {Car.Constraints.VinMaxLength} characters long.");

        RuleFor(x => x.Data.Color)
            .NotEmpty().WithMessage("Color is required.")
            .MaximumLength(Car.Constraints.ColorMaxLength).WithMessage($"Color can be at most {Car.Constraints.ColorMaxLength} characters long.");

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
