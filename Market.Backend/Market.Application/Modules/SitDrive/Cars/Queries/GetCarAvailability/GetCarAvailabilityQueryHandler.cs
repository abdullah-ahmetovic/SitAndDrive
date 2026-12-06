using Market.Application.Modules.SitDrive.Reservations;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryHandler
    : IRequestHandler<GetCarAvailabilityQuery, CarAvailabilityDto>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public GetCarAvailabilityQueryHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<CarAvailabilityDto> Handle(GetCarAvailabilityQuery request, CancellationToken ct)
    {
        var car = _db.Cars.AsNoTracking().Where(x => x.Id == request.CarId);

        var firmId = await car.Select(x => (int?)x.FirmId).FirstOrDefaultAsync(ct);
        if (firmId is null)
            throw new MarketNotFoundException("Auto nije pronađeno.");

        // The same rental length rule as when the reservation is created, so the check does not
        // say "available" for dates that the reservation would then reject.
        var settings = await _db.ApplicationSettings.AsNoTracking().FirstOrDefaultAsync(x => x.FirmId == firmId, ct);
        if (settings is not null)
            RentalPeriodRules.EnsureLength(RentalPeriodRules.Days(request.From, request.To), settings);

        var today = _clock.GetLocalNow().Date;

        return new CarAvailabilityDto
        {
            CarId = request.CarId,
            From = request.From.Date,
            To = request.To.Date,
            IsAvailable = await car.AvailableBetween(request.From, request.To, today).AnyAsync(ct)
        };
    }
}
