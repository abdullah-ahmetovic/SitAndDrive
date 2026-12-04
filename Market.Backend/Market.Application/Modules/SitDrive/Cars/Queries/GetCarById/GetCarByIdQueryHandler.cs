using Market.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;

public sealed class GetCarByIdQueryHandler : IRequestHandler<GetCarByIdQuery, CarDetailsDto>
{
    private readonly IAppDbContext _db;

    public GetCarByIdQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<CarDetailsDto> Handle(GetCarByIdQuery request, CancellationToken ct)
    {
        var car = await _db.Cars
            .AsNoTracking()
            .Include(x => x.Manufacturer)
            .Include(x => x.CarModel)
            .Include(x => x.Branch)
            .Where(x => x.Id == request.Id)
            .Select(x => new CarDetailsDto
            {
                Id = x.Id,

                BranchId = x.BranchId,
                BranchName = x.Branch.Name,

                ManufacturerId = x.ManufacturerId,
                ManufacturerName = x.Manufacturer.Name,

                CarModelId = x.CarModelId,
                CarModelName = x.CarModel.Name,

                LicensePlate = x.LicensePlate,
                Vin = x.Vin,
                Color = x.Color,

                Transmission = x.Transmission,

                Year = x.Year,
                PowerKw = x.PowerKw,
                FuelConsumption = x.FuelConsumption,

                PricePerDay = x.DailyPrice,
                DepositAmount = _db.ApplicationSettings
                    .Where(s => s.FirmId == x.FirmId)
                    .Select(s => s.DepositAmount)
                    .FirstOrDefault(),
                Status = x.Status,

                AverageRating = x.Reservations.Where(r => r.Review != null).Average(r => (double?)r.Review!.Rating),
                ReviewCount = x.Reservations.Count(r => r.Review != null),

                Images = x.Images
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.Id)
                    .Select(i => new CarImageDto(i.Id, i.IsMain))
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        return car ?? throw new MarketNotFoundException("Auto nije pronađeno.");
    }
}