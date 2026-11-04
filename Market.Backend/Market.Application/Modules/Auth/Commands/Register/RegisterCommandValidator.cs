namespace Market.Application.Modules.Auth.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public const int MinimumAge = 18;

    public RegisterCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(80).WithMessage("First name can have at most 80 characters.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(80).WithMessage("Last name can have at most 80 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email is not valid.")
            .MaximumLength(150).WithMessage("Email can have at most 150 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must have at least 8 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(30).WithMessage("Phone number can have at most 30 characters.");

        RuleFor(x => x.DriverLicenseNumber)
            .NotEmpty().WithMessage("Driver license number is required.")
            .MaximumLength(50).WithMessage("Driver license number can have at most 50 characters.");

        RuleFor(x => x.DateOfBirth)
            .Must(date => date.Date <= timeProvider.GetUtcNow().UtcDateTime.Date.AddYears(-MinimumAge))
            .WithMessage($"Customer must be at least {MinimumAge} years old.");
    }
}
