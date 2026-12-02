using Market.Application.Modules.SitDrive.Cars.Csv;

namespace Market.Application.Modules.SitDrive.Cars.Commands.ImportCars;

public sealed class ImportCarsCommandValidator : AbstractValidator<ImportCarsCommand>
{
    public ImportCarsCommandValidator()
    {
        RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Fajl je prazan.")
            .LessThanOrEqualTo(CarCsv.MaxFileBytes).WithMessage("CSV fajl može imati najviše 1 MB.");
    }
}
