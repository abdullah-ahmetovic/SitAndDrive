using System.Globalization;
using Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;
using Market.Application.Modules.SitDrive.Cars.Csv;
using Microsoft.Extensions.Logging;

namespace Market.Application.Modules.SitDrive.Cars.Commands.ImportCars;

/// <summary>
/// Each row is sent as a <see cref="CreateCarCommand"/>, so an imported car passes the same validator
/// and duplicate checks as a car added on the form. A wrong row is reported and the others are still imported.
/// Rows are saved one by one, so the result says exactly which rows were saved, also after a database error.
/// </summary>
public sealed class ImportCarsCommandHandler : IRequestHandler<ImportCarsCommand, ImportCarsResultDto>
{
    private readonly IAppDbContext _db;
    private readonly ISender _sender;
    private readonly ILogger<ImportCarsCommandHandler> _logger;

    public const string DatabaseErrorMessage = "Red nije spremljen zbog greške u bazi podataka.";

    public ImportCarsCommandHandler(IAppDbContext db, ISender sender, ILogger<ImportCarsCommandHandler> logger)
    {
        _db = db;
        _sender = sender;
        _logger = logger;
    }

    public async Task<ImportCarsResultDto> Handle(ImportCarsCommand request, CancellationToken ct)
    {
        using var reader = new StreamReader(request.Content, detectEncodingFromByteOrderMarks: true);
        var lines = new List<string>();
        while (await reader.ReadLineAsync(ct) is { } line)
            lines.Add(line);

        var header = lines.Count > 0 ? CarCsv.ParseLine(lines[0]) : [];
        if (!header.SequenceEqual(CarCsv.Header, StringComparer.OrdinalIgnoreCase))
            throw new MarketBusinessRuleException("cars.import.header",
                "Prvi red mora biti zaglavlje: " + string.Join(CarCsv.Separator, CarCsv.Header) + ".");

        var dataRows = lines.Skip(1).Select((text, i) => (Row: i + 2, Text: text)).Where(x => x.Text.Trim().Length > 0).ToList();
        if (dataRows.Count == 0)
            throw new MarketBusinessRuleException("cars.import.empty", "Fajl nema nijedan red s autom.");
        if (dataRows.Count > CarCsv.MaxRows)
            throw new MarketBusinessRuleException("cars.import.too_many", $"Fajl može imati najviše {CarCsv.MaxRows} auta.");

        // Names from the file are matched without regard to letter case.
        var manufacturers = await _db.Manufacturers.AsNoTracking().ToListAsync(ct);
        var models = await _db.CarModels.AsNoTracking().ToListAsync(ct);
        var branches = await _db.Branches.AsNoTracking().ToListAsync(ct);

        var imported = 0;
        var errors = new List<ImportRowErrorDto>();

        foreach (var (row, text) in dataRows)
        {
            try
            {
                var f = CarCsv.ParseLine(text);
                if (f.Count != CarCsv.Header.Length)
                    throw new MarketBusinessRuleException("cars.import.columns", $"Red mora imati {CarCsv.Header.Length} kolona, a ima {f.Count}.");

                var manufacturer = manufacturers.FirstOrDefault(x => Same(x.Name, f[2]))
                    ?? throw new MarketNotFoundException($"Proizvođač \"{f[2]}\" ne postoji.");
                var model = models.FirstOrDefault(x => x.ManufacturerId == manufacturer.Id && Same(x.Name, f[3]))
                    ?? throw new MarketNotFoundException($"Model \"{f[3]}\" ne postoji za proizvođača {manufacturer.Name}.");
                var branch = branches.FirstOrDefault(x => Same(x.Name, f[4]))
                    ?? throw new MarketNotFoundException($"Poslovnica \"{f[4]}\" ne postoji.");

                var data = new CreateCarRequestDto
                {
                    LicensePlate = f[0],
                    Vin = f[1],
                    ManufacturerId = manufacturer.Id,
                    CarModelId = model.Id,
                    BranchId = branch.Id,
                    Color = f[5],
                    Year = ParseInt(f[6], "Godina"),
                    Transmission = Same(f[7], "Automatik") ? CarTransmission.Automatic
                        : Same(f[7], "Manuelni") ? CarTransmission.Manual
                        : throw new MarketBusinessRuleException("cars.import.transmission", "Mjenjač mora biti Manuelni ili Automatik."),
                    PowerKw = (double)ParseDecimal(f[8], "Snaga"),
                    FuelConsumption = (double)ParseDecimal(f[9], "Potrošnja"),
                    DailyPrice = ParseDecimal(f[10], "Cijena"),
                    Status = Same(f[11], "Aktivan") ? EntityStatus.Active
                        : Same(f[11], "Neaktivan") ? EntityStatus.Inactive
                        : throw new MarketBusinessRuleException("cars.import.status", "Status mora biti Aktivan ili Neaktivan.")
                };

                await _sender.Send(new CreateCarCommand(data), ct);
                imported++;
            }
            catch (ValidationException ex)
            {
                errors.Add(new ImportRowErrorDto(row, string.Join(" ", ex.Errors.Select(e => e.ErrorMessage).Distinct())));
            }
            catch (Exception ex) when (ex is MarketNotFoundException or MarketBusinessRuleException or MarketConflictException)
            {
                errors.Add(new ImportRowErrorDto(row, ex.Message));
            }
            catch (DbUpdateException ex)
            {
                // An unexpected database error on this row: the rows before it are already saved, so the import
                // goes on and reports the row. The car that failed is removed from the DbContext, otherwise the
                // next row's SaveChanges would try to save it again and fail too.
                _logger.LogError(ex, "CSV import: row {Row} could not be saved.", row);
                ForgetUnsavedCars();
                errors.Add(new ImportRowErrorDto(row, DatabaseErrorMessage));
            }
        }

        return new ImportCarsResultDto(imported, errors);
    }

    private void ForgetUnsavedCars()
    {
        foreach (var car in _db.Cars.Local.Where(x => _db.Cars.Entry(x).State == EntityState.Added).ToList())
            _db.Cars.Entry(car).State = EntityState.Detached;
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static int ParseInt(string text, string field) =>
        int.TryParse(text, NumberStyles.Integer, CarCsv.Culture, out var value)
            ? value
            : throw new MarketBusinessRuleException("cars.import.number", $"{field} mora biti cijeli broj.");

    // No thousands separator: in the Bosnian format "." is one, so "80.50" would be read as 8050.
    private static decimal ParseDecimal(string text, string field) =>
        decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CarCsv.Culture, out var value)
            ? value
            : throw new MarketBusinessRuleException("cars.import.number", $"{field} mora biti broj s decimalnim zarezom (npr. 85,50).");
}
