namespace Market.Application.Modules.SitDrive.Cars.Commands.ImportCars;

/// <summary>Adds the cars from a CSV file in the <see cref="Csv.CarCsv"/> format.</summary>
public sealed record ImportCarsCommand(Stream Content, long Length) : IRequest<ImportCarsResultDto>;

/// <param name="Imported">How many rows became new cars.</param>
/// <param name="Errors">The rows that were not imported, with the reason.</param>
public sealed record ImportCarsResultDto(int Imported, List<ImportRowErrorDto> Errors);

/// <param name="Row">Line number in the file, the header is line 1.</param>
public sealed record ImportRowErrorDto(int Row, string Message);
