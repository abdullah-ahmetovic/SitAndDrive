namespace Market.Application.Modules.SitDrive.Settings.Commands.UpdateSettings;

public sealed class UpdateSettingsCommandValidator : AbstractValidator<UpdateSettingsCommand>
{
    public UpdateSettingsCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Naziv firme je obavezan.")
            .MaximumLength(150).WithMessage("Naziv firme može imati najviše 150 znakova.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Adresa je obavezna.")
            .MaximumLength(200).WithMessage("Adresa može imati najviše 200 znakova.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email je obavezan.")
            .EmailAddress().WithMessage("Email nije ispravan.")
            .MaximumLength(150).WithMessage("Email može imati najviše 150 znakova.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Broj telefona je obavezan.")
            .MaximumLength(30).WithMessage("Broj telefona može imati najviše 30 znakova.");

        RuleFor(x => x.MinRentalDays)
            .GreaterThan(0).WithMessage("Najkraći najam mora biti bar 1 dan.");

        RuleFor(x => x.MaxRentalDays)
            .GreaterThanOrEqualTo(x => x.MinRentalDays)
            .WithMessage("Najduži najam ne može biti kraći od najkraćeg.")
            .LessThanOrEqualTo(365)
            .WithMessage("Najduži najam može trajati najviše 365 dana.");

        RuleFor(x => x.CancellationHoursBeforePickup)
            .InclusiveBetween(0, 720).WithMessage("Broj sati za otkazivanje mora biti između 0 i 720.");

        RuleFor(x => x.DepositAmount)
            .GreaterThanOrEqualTo(0m).WithMessage("Kaucija ne može biti negativna.")
            .PrecisionScale(18, 2, true).WithMessage("Kaucija može imati najviše 2 decimale.");
    }
}
