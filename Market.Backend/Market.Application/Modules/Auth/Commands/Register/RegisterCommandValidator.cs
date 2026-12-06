namespace Market.Application.Modules.Auth.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public const int MinimumAge = 18;
    public const int MaximumAge = 100;

    public RegisterCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Ime je obavezno.")
            .MaximumLength(80).WithMessage("Ime može imati najviše 80 znakova.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Prezime je obavezno.")
            .MaximumLength(80).WithMessage("Prezime može imati najviše 80 znakova.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email je obavezan.")
            .EmailAddress().WithMessage("Email nije ispravan.")
            .MaximumLength(150).WithMessage("Email može imati najviše 150 znakova.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Lozinka je obavezna.")
            .MinimumLength(8).WithMessage("Lozinka mora imati najmanje 8 znakova.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Broj telefona je obavezan.")
            .MaximumLength(30).WithMessage("Broj telefona može imati najviše 30 znakova.");

        RuleFor(x => x.DriverLicenseNumber)
            .NotEmpty().WithMessage("Broj vozačke dozvole je obavezan.")
            .MaximumLength(50).WithMessage("Broj vozačke dozvole može imati najviše 50 znakova.");

        // A missing date arrives as DateTime.MinValue, which is "old enough", so it must be required first.
        RuleFor(x => x.DateOfBirth)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Datum rođenja je obavezan.")
            .Must(date => date.Date >= timeProvider.GetLocalNow().Date.AddYears(-MaximumAge))
            .WithMessage($"Datum rođenja nije ispravan (najviše {MaximumAge} godina).")
            .Must(date => date.Date <= timeProvider.GetLocalNow().Date.AddYears(-MinimumAge))
            .WithMessage($"Kupac mora imati najmanje {MinimumAge} godina.");
    }
}
