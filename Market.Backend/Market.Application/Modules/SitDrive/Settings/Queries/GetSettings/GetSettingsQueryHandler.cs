namespace Market.Application.Modules.SitDrive.Settings.Queries.GetSettings;

public sealed class GetSettingsQueryHandler(IAppDbContext ctx) : IRequestHandler<GetSettingsQuery, SettingsDto>
{
    public async Task<SettingsDto> Handle(GetSettingsQuery request, CancellationToken ct)
    {
        return await ctx.ApplicationSettings
            .AsNoTracking()
            .Select(x => new SettingsDto
            {
                CompanyName = x.Company.Name,
                Address = x.Company.Address,
                Email = x.Company.Email,
                PhoneNumber = x.Company.PhoneNumber,
                MinRentalDays = x.MinRentalDays,
                MaxRentalDays = x.MaxRentalDays,
                CancellationHoursBeforePickup = x.CancellationHoursBeforePickup,
                DepositAmount = x.DepositAmount
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException("Postavke nisu pronađene.");
    }
}
