namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class GetCarAvailabilityQueryHandler
    : IRequestHandler<GetCarAvailabilityQuery, CarAvailabilityDto?>
{
    private readonly IAppDbContext _db;

    public GetCarAvailabilityQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<CarAvailabilityDto?> Handle(GetCarAvailabilityQuery request, CancellationToken ct)
    {
        var car = _db.Cars.AsNoTracking().Where(x => x.Id == request.CarId);

        if (!await car.AnyAsync(ct))
            return null;

        return new CarAvailabilityDto
        {
            CarId = request.CarId,
            From = request.From,
            To = request.To,
            IsAvailable = await car.AvailableBetween(request.From, request.To).AnyAsync(ct)
        };
    }
}
