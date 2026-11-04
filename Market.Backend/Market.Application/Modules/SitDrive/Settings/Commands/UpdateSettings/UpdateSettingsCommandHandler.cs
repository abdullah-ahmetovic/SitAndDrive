namespace Market.Application.Modules.SitDrive.Settings.Commands.UpdateSettings;

public sealed class UpdateSettingsCommandHandler(IAppDbContext ctx) : IRequestHandler<UpdateSettingsCommand>
{
    public async Task Handle(UpdateSettingsCommand request, CancellationToken ct)
    {
        var settings = await ctx.ApplicationSettings
            .Include(x => x.Company)
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException("Postavke nisu pronađene.");

        settings.Company.Name = request.CompanyName.Trim();
        settings.Company.Address = request.Address.Trim();
        settings.Company.Email = request.Email.Trim();
        settings.Company.PhoneNumber = request.PhoneNumber.Trim();

        settings.MinRentalDays = request.MinRentalDays;
        settings.MaxRentalDays = request.MaxRentalDays;
        settings.CancellationHoursBeforePickup = request.CancellationHoursBeforePickup;
        settings.DepositAmount = request.DepositAmount;

        await ctx.SaveChangesAsync(ct);
    }
}
