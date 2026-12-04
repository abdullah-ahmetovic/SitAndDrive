namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryHandler
    : IRequestHandler<GetCarAvailabilityQuery, CarAvailabilityDto>
{
    private readonly IAppDbContext _db;

    public GetCarAvailabilityQueryHandler(IAppDbContext db)
    {
        _db = db;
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
        var days = (request.To.Date - request.From.Date).Days;
        if (settings is not null && (days < settings.MinRentalDays || days > settings.MaxRentalDays))
            throw new MarketBusinessRuleException(
                "reservation.rental_length",
                $"Najam mora trajati između {settings.MinRentalDays} i {settings.MaxRentalDays} dana.");

        return new CarAvailabilityDto
        {
            CarId = request.CarId,
            From = request.From,
            To = request.To,
            IsAvailable = await car.AvailableBetween(request.From, request.To).AnyAsync(ct)
        };
    }
}
