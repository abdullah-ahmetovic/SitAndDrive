using Market.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Commands.UpdateCar;

public sealed class UpdateCarCommandHandler : IRequestHandler<UpdateCarCommand>
{
    private readonly IAppDbContext _db;

    public UpdateCarCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(UpdateCarCommand request, CancellationToken ct)
    {
        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Auto nije pronađeno.");

        var d = request.Data;

        // FK checks
        if (!await _db.Branches.AnyAsync(x => x.Id == d.BranchId, ct))
            throw new MarketConflictException("Odabrana poslovnica ne postoji.");

        if (!await _db.Manufacturers.AnyAsync(x => x.Id == d.ManufacturerId, ct))
            throw new MarketConflictException("Odabrani proizvođač ne postoji.");

        // The model must belong to the chosen manufacturer (no "BMW Golf 7").
        if (!await _db.CarModels.AnyAsync(x => x.Id == d.CarModelId && x.ManufacturerId == d.ManufacturerId, ct))
            throw new MarketConflictException("Odabrani model ne postoji ili ne pripada odabranom proizvođaču.");

        var licensePlate = d.LicensePlate.Trim();
        var vin = d.Vin.Trim();

        // Unique checks within the firm on the trimmed values, deleted cars included (the unique index holds them).
        var otherCars = _db.Cars.IgnoreQueryFilters().Where(x => x.Id != car.Id && x.FirmId == car.FirmId);

        if (await otherCars.AnyAsync(x => x.LicensePlate == licensePlate, ct))
            throw new MarketConflictException("Auto s ovom registarskom oznakom već postoji ili je ranije obrisano.");

        if (await otherCars.AnyAsync(x => x.Vin == vin, ct))
            throw new MarketConflictException("Auto s ovim VIN brojem već postoji ili je ranije obrisano.");

        // Once the car was rented or booked it is a known vehicle: a different manufacturer, model or VIN
        // would be another car. The admin adds a new car instead. Plate, price, color etc. can still change.
        var identityChanged = car.ManufacturerId != d.ManufacturerId || car.CarModelId != d.CarModelId || car.Vin != vin;
        if (identityChanged && await _db.Reservations.AnyAsync(x => x.CarId == car.Id
                && x.Status != ReservationStatus.Cancelled && x.Status != ReservationStatus.Rejected, ct))
            throw new MarketBusinessRuleException("car.identity_locked",
                "Proizvođač, model i VIN se ne mogu mijenjati za auto koje ima rezervacije ili završene najmove. Dodajte novo auto.");

        car.BranchId = d.BranchId;
        car.ManufacturerId = d.ManufacturerId;
        car.CarModelId = d.CarModelId;

        car.LicensePlate = licensePlate;
        car.Vin = vin;
        car.Color = d.Color.Trim();

        car.Transmission = d.Transmission;

        car.Year = d.Year;
        car.PowerKw = d.PowerKw;
        car.FuelConsumption = d.FuelConsumption;

        car.DailyPrice = d.DailyPrice;
        car.Status = d.Status;

        await _db.SaveChangesAsync(ct);
    }
}