namespace Market.Application.Modules.Auth.Queries.IsEmailAvailable;

public sealed class IsEmailAvailableQueryHandler(IAppDbContext ctx)
    : IRequestHandler<IsEmailAvailableQuery, bool>
{
    public async Task<bool> Handle(IsEmailAvailableQuery request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        return !await ctx.People.AnyAsync(x => x.Email.ToLower() == email, ct);
    }
}
