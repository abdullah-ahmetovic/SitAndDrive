namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;

public sealed class CarAvailabilityDto
{
    public int CarId { get; init; }
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public bool IsAvailable { get; init; }
}
