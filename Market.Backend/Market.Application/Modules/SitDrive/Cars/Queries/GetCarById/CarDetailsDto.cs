using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;

public sealed class CarDetailsDto
{
    public int Id { get; init; }

    public int BranchId { get; init; }
    public string BranchName { get; init; } = default!;

    public int ManufacturerId { get; init; }
    public string ManufacturerName { get; init; } = default!;

    public int CarModelId { get; init; }
    public string CarModelName { get; init; } = default!;
    public string LicensePlate { get; init; } = default!;
    /// <summary>Only for the administrator (the car form); the public catalogue does not need it.</summary>
    public string? Vin { get; init; }
    public string Color { get; init; } = default!;

    public CarTransmission Transmission { get; init; }

    public int Year { get; init; }
    public double PowerKw { get; init; }
    public double FuelConsumption { get; init; }

    public decimal PricePerDay { get; init; }
    public decimal DepositAmount { get; init; }

    public EntityStatus Status { get; init; }

    public double? AverageRating { get; init; }
    public int ReviewCount { get; init; }

    /// <summary>Photos for the gallery, the main photo first.</summary>
    public List<CarImageDto> Images { get; init; } = new();
}

public sealed record CarImageDto(int Id, bool IsMain);