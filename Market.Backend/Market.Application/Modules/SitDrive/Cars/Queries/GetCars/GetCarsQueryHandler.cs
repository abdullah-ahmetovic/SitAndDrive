using System.Linq.Expressions;
using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCars;

public sealed class GetCarsQueryHandler : IRequestHandler<GetCarsQuery, PageResult<CarListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _user;
    private readonly TimeProvider _clock;

    public GetCarsQueryHandler(IAppDbContext db, IAppCurrentUser user, TimeProvider clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    public async Task<PageResult<CarListItemDto>> Handle(GetCarsQuery request, CancellationToken ct)
    {
        // Base query
        var query = _db.Cars
            .AsNoTracking()
            .Include(x => x.Manufacturer)
            .Include(x => x.CarModel)
            .Include(x => x.Branch)
            .AsQueryable();

        // Filters
        if (request.BranchId.HasValue)
            query = query.Where(x => x.BranchId == request.BranchId.Value);

        if (request.ManufacturerId.HasValue)
            query = query.Where(x => x.ManufacturerId == request.ManufacturerId.Value);

        if (request.CarModelId.HasValue)
            query = query.Where(x => x.CarModelId == request.CarModelId.Value);

        if (request.YearFrom.HasValue)
            query = query.Where(x => x.Year >= request.YearFrom.Value);

        if (request.YearTo.HasValue)
            query = query.Where(x => x.Year <= request.YearTo.Value);

        if (request.PriceFrom.HasValue)
            query = query.Where(x => x.DailyPrice >= request.PriceFrom.Value);

        if (request.PriceTo.HasValue)
            query = query.Where(x => x.DailyPrice <= request.PriceTo.Value);

        // The catalogue is public: a guest or customer always gets only the offered cars, whatever the
        // request says. Only the administrator can list inactive cars.
        if (!_user.IsAdmin)
            query = query.Where(x => x.Status == EntityStatus.Active);
        else if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status.Value);

        if (request.AvailableFrom.HasValue && request.AvailableTo.HasValue)
        {
            var from = request.AvailableFrom.Value;
            var to = request.AvailableTo.Value;

            // The same rental length as the reservation, so a car found here can be booked for these dates.
            var settings = await _db.ApplicationSettings.AsNoTracking().FirstOrDefaultAsync(ct);
            if (settings is not null)
                RentalPeriodRules.EnsureLength(RentalPeriodRules.Days(from, to), settings);

            query = query.AvailableBetween(from, to, _clock.GetLocalNow().Date);
        }

        // Project to DTO (after filters)
        var dtoQuery = Sort(query, request.SortBy, request.SortDescending)
            .Select(x => new CarListItemDto
            {
                Id = x.Id,
                LicensePlate = x.LicensePlate,
                Year = x.Year,
                PricePerDay = x.DailyPrice,
                Transmission = x.Transmission,
                Color = x.Color,
                FuelConsumption = x.FuelConsumption,
                PowerKw = x.PowerKw,

                ManufacturerId = x.ManufacturerId,
                ManufacturerName = x.Manufacturer.Name,

                CarModelId = x.CarModelId,
                CarModelName = x.CarModel.Name,

                BranchId = x.BranchId,
                BranchName = x.Branch.Name,

                AverageRating = x.Reservations.Where(r => r.Review != null).Average(r => (double?)r.Review!.Rating),
                ReviewCount = x.Reservations.Count(r => r.Review != null),
                MainImageId = x.Images.Where(i => i.IsMain).Select(i => (int?)i.Id).FirstOrDefault()
            });

        // Paging on the server (PageResult + PageRequest)
        return await PageResult<CarListItemDto>.FromQueryableAsync(dtoQuery, request.Paging, ct, includeTotal: true);
    }

    /// <summary>
    /// Sorts by the clicked column on the server, so the order is right across all pages.
    /// Id is the second key, so rows with the same value keep a stable order between pages.
    /// Without a column the newest cars come first.
    /// </summary>
    private static IQueryable<Car> Sort(IQueryable<Car> query, string? sortBy, bool descending) => sortBy switch
    {
        "id" => By(query, x => x.Id, descending),
        "licensePlate" => By(query, x => x.LicensePlate, descending),
        "manufacturer" => By(query, x => x.Manufacturer.Name, descending),
        "model" => By(query, x => x.CarModel.Name, descending),
        "year" => By(query, x => x.Year, descending),
        "transmission" => By(query, x => x.Transmission, descending),
        "pricePerDay" => By(query, x => x.DailyPrice, descending),
        "branch" => By(query, x => x.Branch.Name, descending),
        "rating" => By(query, x => x.Reservations.Where(r => r.Review != null).Average(r => (double?)r.Review!.Rating), descending),
        _ => query.OrderByDescending(x => x.Id)
    };

    private static IQueryable<Car> By<TKey>(IQueryable<Car> query, Expression<Func<Car, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key).ThenBy(x => x.Id) : query.OrderBy(key).ThenBy(x => x.Id);
}