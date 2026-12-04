namespace Market.Application.Modules.SitDrive.Cars.Commands.UploadCarImage;

public sealed class UploadCarImageCommandValidator : AbstractValidator<UploadCarImageCommand>
{
    public UploadCarImageCommandValidator()
    {
        RuleFor(x => x.CarId).GreaterThan(0);

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Naziv fajla je obavezan.")
            .MaximumLength(CarImage.Constraints.OriginalFileNameMaxLength)
            .WithMessage($"Naziv fajla može imati najviše {CarImage.Constraints.OriginalFileNameMaxLength} znakova.");

        RuleFor(x => x.ContentType)
            .Must(type => CarImage.Constraints.Extensions.ContainsKey(type ?? string.Empty))
            .WithMessage("Dozvoljene su samo slike JPG, PNG ili WEBP.");

        RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Fajl je prazan.")
            .LessThanOrEqualTo(CarImage.Constraints.MaxSizeBytes)
            .WithMessage($"Slika može imati najviše {CarImage.Constraints.MaxSizeBytes / (1024 * 1024)} MB.");
    }
}
