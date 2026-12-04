namespace Market.Application.Modules.SitDrive.Lookups.Queries.GetManufacturers;

public sealed record GetManufacturersQuery : IRequest<List<LookupItemDto>>;

public sealed class GetManufacturersQueryHandler(IAppDbContext db) : IRequestHandler<GetManufacturersQuery, List<LookupItemDto>>
{
    public Task<List<LookupItemDto>> Handle(GetManufacturersQuery request, CancellationToken ct) =>
        db.Manufacturers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LookupItemDto(x.Id, x.Name))
            .ToListAsync(ct);
}
