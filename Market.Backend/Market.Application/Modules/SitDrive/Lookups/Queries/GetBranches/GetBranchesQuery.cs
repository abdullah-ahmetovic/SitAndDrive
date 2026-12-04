namespace Market.Application.Modules.SitDrive.Lookups.Queries.GetBranches;

public sealed record GetBranchesQuery : IRequest<List<LookupItemDto>>;

public sealed class GetBranchesQueryHandler(IAppDbContext db) : IRequestHandler<GetBranchesQuery, List<LookupItemDto>>
{
    public Task<List<LookupItemDto>> Handle(GetBranchesQuery request, CancellationToken ct) =>
        db.Branches.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LookupItemDto(x.Id, x.Name))
            .ToListAsync(ct);
}
