namespace Market.Application.Modules.Finance.ExchangeRates.Commands.Delete;

public sealed class DeleteExchangeRateCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteExchangeRateCommand, Unit>
{
    public async Task<Unit> Handle(DeleteExchangeRateCommand request, CancellationToken ct)
    {
        var rate = await ctx.ExchangeRates
            .Include(x => x.Currency)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (rate is null)
            throw new MarketNotFoundException($"Kurs (ID={request.Id}) nije pronađen.");

        if (rate.Currency?.Code == FixedRate.EuroCode)
            throw new MarketBusinessRuleException("exchangeRate.fixedEuro",
                "Kurs EUR je fiksan (1,95583 KM) i ne može se obrisati.");

        // Soft delete: from now on the previous rate of the currency is used again for this period.
        ctx.ExchangeRates.Remove(rate);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
