namespace Market.Application.Modules.SitDrive.Lookups.Queries.GetCarModels;

/// <param name="ManufacturerId">Only the models of this manufacturer; all models when null.</param>
public sealed record GetCarModelsQuery(int? ManufacturerId) : IRequest<List<CarModelLookupDto>>;

public sealed class GetCarModelsQueryHandler(IAppDbContext db) : IRequestHandler<GetCarModelsQuery, List<CarModelLookupDto>>
{
    public Task<List<CarModelLookupDto>> Handle(GetCarModelsQuery request, CancellationToken ct) =>
        db.CarModels.AsNoTracking()
            .Where(x => request.ManufacturerId == null || x.ManufacturerId == request.ManufacturerId)
            .OrderBy(x => x.Name)
            .Select(x => new CarModelLookupDto(x.Id, x.Name, x.ManufacturerId))
            .ToListAsync(ct);
}
