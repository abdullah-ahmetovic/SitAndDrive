namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed record GetCarAvailabilityQuery(int CarId, DateTime From, DateTime To)
    : IRequest<CarAvailabilityDto?>;
