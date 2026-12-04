using Market.Application.Abstractions;
using Market.Domain.SitDrive.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;

public sealed class CreateCarCommandHandler : IRequestHandler<CreateCarCommand, int>
{
    private readonly IAppDbContext _db;

    public CreateCarCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<int> Handle(CreateCarCommand request, CancellationToken ct)
    {
        var d = request.Data;

        // FK existence checks. The car belongs to the firm of its branch.
        var branch = await _db.Branches.FirstOrDefaultAsync(x => x.Id == d.BranchId, ct)
            ?? throw new MarketConflictException("Odabrana poslovnica ne postoji.");

        if (!await _db.Manufacturers.AnyAsync(x => x.Id == d.ManufacturerId, ct))
            throw new MarketConflictException("Odabrani proizvođač ne postoji.");

        // The model must belong to the chosen manufacturer (no "BMW Golf 7").
        if (!await _db.CarModels.AnyAsync(x => x.Id == d.CarModelId && x.ManufacturerId == d.ManufacturerId, ct))
            throw new MarketConflictException("Odabrani model ne postoji ili ne pripada odabranom proizvođaču.");

        var licensePlate = d.LicensePlate.Trim();
        var vin = d.Vin.Trim();

        // Unique checks (FirmId + LicensePlate) and (FirmId + Vin) on the trimmed values that are saved.
        // Deleted cars count too, because the unique index still holds their plate and VIN.
        var firmCars = _db.Cars.IgnoreQueryFilters().Where(x => x.FirmId == branch.FirmId);

        if (await firmCars.AnyAsync(x => x.LicensePlate == licensePlate, ct))
            throw new MarketConflictException("Auto s ovom registarskom oznakom već postoji ili je ranije obrisano.");

        if (await firmCars.AnyAsync(x => x.Vin == vin, ct))
            throw new MarketConflictException("Auto s ovim VIN brojem već postoji ili je ranije obrisano.");

        var car = new Car
        {
            FirmId = branch.FirmId,
            BranchId = d.BranchId,
            ManufacturerId = d.ManufacturerId,
            CarModelId = d.CarModelId,
            LicensePlate = licensePlate,
            Vin = vin,
            Color = d.Color.Trim(),
            Transmission = d.Transmission,
            Year = d.Year,
            PowerKw = d.PowerKw,
            FuelConsumption = d.FuelConsumption,
            DailyPrice = d.DailyPrice,
            Status = d.Status,
            IsDeleted = false
        };

        _db.Cars.Add(car);
        await _db.SaveChangesAsync(ct);

        return car.Id;
    }
}