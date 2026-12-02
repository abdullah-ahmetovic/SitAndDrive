using Market.Application.Common;
using Market.Domain.SitDrive.Enums;
using MediatR;

namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCars;

public sealed record GetCarsQuery(
    PageRequest Paging,
    int? BranchId,
    int? ManufacturerId,
    int? CarModelId,
    int? YearFrom,
    int? YearTo,
    decimal? PriceFrom,
    decimal? PriceTo,
    EntityStatus? Status = null,
    DateTime? AvailableFrom = null,
    DateTime? AvailableTo = null,
    string? SortBy = null,
    bool SortDescending = false
) : IRequest<PageResult<CarListItemDto>>
{
    /// <summary>Columns the car table can be sorted by (the same names as the table columns).</summary>
    public static readonly string[] SortColumns =
        ["id", "licensePlate", "manufacturer", "model", "year", "transmission", "pricePerDay", "branch", "rating"];
}