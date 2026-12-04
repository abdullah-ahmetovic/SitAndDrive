using System.Text;
using Market.Application.Modules.SitDrive.Cars.Csv;

namespace Market.Application.Modules.SitDrive.Cars.Queries.ExportCars;

public sealed class ExportCarsQueryHandler : IRequestHandler<ExportCarsQuery, byte[]>
{
    private readonly IAppDbContext _db;

    public ExportCarsQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<byte[]> Handle(ExportCarsQuery request, CancellationToken ct)
    {
        var cars = await _db.Cars
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.LicensePlate, x.Vin, Manufacturer = x.Manufacturer.Name, Model = x.CarModel.Name,
                Branch = x.Branch.Name, x.Color, x.Year, x.Transmission, x.PowerKw, x.FuelConsumption,
                x.DailyPrice, x.Status
            })
            .ToListAsync(ct);

        var csv = new StringBuilder();
        csv.AppendLine(CarCsv.FormatLine(CarCsv.Header));

        foreach (var car in cars)
        {
            csv.AppendLine(CarCsv.FormatLine(
            [
                car.LicensePlate, car.Vin, car.Manufacturer, car.Model, car.Branch, car.Color,
                car.Year.ToString(CarCsv.Culture),
                CarCsv.TransmissionText(car.Transmission),
                car.PowerKw.ToString("0.##", CarCsv.Culture),
                car.FuelConsumption.ToString("0.0#", CarCsv.Culture),
                car.DailyPrice.ToString("0.00", CarCsv.Culture),
                CarCsv.StatusText(car.Status)
            ]));
        }

        // UTF-8 with a BOM, so Excel shows č, ć, đ, š and ž correctly.
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
}
