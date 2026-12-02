namespace Market.Application.Modules.SitDrive.Cars.Queries.ExportCars;

/// <summary>All cars (not deleted) as a CSV file in the <see cref="Csv.CarCsv"/> format.</summary>
public sealed record ExportCarsQuery : IRequest<byte[]>;
