namespace Market.Application.Modules.Auth.Commands.Login;

/// <summary>
/// FluentValidation validator for <see cref="LoginCommand"/>.
/// </summary>
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email je obavezan.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Lozinka je obavezna.")
            .MinimumLength(8).WithMessage("Lozinka mora imati najmanje 8 znakova.");

        // Fingerprint is optional, but if provided, you can limit its length
        RuleFor(x => x.Fingerprint)
            .MaximumLength(256).WithMessage("Otisak uređaja može imati najviše 256 znakova.")
            .When(x => x.Fingerprint is not null);
    }
}