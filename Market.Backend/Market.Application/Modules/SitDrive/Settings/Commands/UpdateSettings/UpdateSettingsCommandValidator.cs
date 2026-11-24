namespace Market.Application.Modules.SitDrive.Settings.Commands.UpdateSettings;

public sealed class UpdateSettingsCommandValidator : AbstractValidator<UpdateSettingsCommand>
{
    public UpdateSettingsCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required.")
            .MaximumLength(120).WithMessage("Company name can have at most 120 characters.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Address is required.")
            .MaximumLength(200).WithMessage("Address can have at most 200 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email is not valid.")
            .MaximumLength(150).WithMessage("Email can have at most 150 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(30).WithMessage("Phone number can have at most 30 characters.");

        RuleFor(x => x.MinRentalDays)
            .GreaterThan(0).WithMessage("Minimum rental days must be above 0.");

        RuleFor(x => x.MaxRentalDays)
            .GreaterThanOrEqualTo(x => x.MinRentalDays)
            .WithMessage("Maximum rental days cannot be below the minimum.");

        RuleFor(x => x.CancellationHoursBeforePickup)
            .InclusiveBetween(0, 720).WithMessage("Cancellation hours must be between 0 and 720.");

        RuleFor(x => x.DepositAmount)
            .GreaterThanOrEqualTo(0m).WithMessage("Deposit cannot be negative.")
            .PrecisionScale(18, 2, true).WithMessage("Deposit can have at most 2 decimal places.");
    }
}
