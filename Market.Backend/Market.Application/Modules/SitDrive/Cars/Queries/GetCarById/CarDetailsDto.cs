using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;

public sealed class CarDetailsDto
{
    public int Id { get; init; }

    public int FirmId { get; init; }

    public int BranchId { get; init; }
    public string BranchName { get; init; } = default!;

    public int ManufacturerId { get; init; }
    public string ManufacturerName { get; init; } = default!;

    public int CarModelId { get; init; }
    public string CarModelName { get; init; } = default!;
    public string LicensePlate { get; init; } = default!;
    public string Vin { get; init; } = default!;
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