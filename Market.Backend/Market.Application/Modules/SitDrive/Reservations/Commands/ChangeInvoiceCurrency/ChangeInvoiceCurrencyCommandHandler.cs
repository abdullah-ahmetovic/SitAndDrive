namespace Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;

public sealed class ChangeInvoiceCurrencyCommandHandler : IRequestHandler<ChangeInvoiceCurrencyCommand>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly ICurrencyConverter _converter;

    public ChangeInvoiceCurrencyCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, ICurrencyConverter converter)
    {
        _db = db;
        _currentUser = currentUser;
        _converter = converter;
    }

    public async Task Handle(ChangeInvoiceCurrencyCommand request, CancellationToken ct)
    {
        var isAdmin = _currentUser.IsAdmin;
        var userId = _currentUser.UserId;

        // Another customer's invoice looks missing, so nobody can probe which ids exist.
        var invoice = await _db.Invoices
            .Where(x => x.ReservationId == request.ReservationId)
            .Where(x => isAdmin || x.Reservation.Customer.PersonId == userId)
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException("Invoice was not found.");

        // The amount in the chosen currency is fixed by the payment, so the currency cannot change after it.
        var isPaid = await _db.Transactions
            .AnyAsync(x => x.InvoiceId == invoice.Id && x.Type == TransactionType.Payment, ct);

        if (isPaid)
            throw new MarketConflictException("The currency can be changed only before the invoice is paid.");

        // Unknown or disabled currency → 404, a currency without a valid rate → 409 (both from the converter).
        var conversion = await _converter.ConvertAsync(invoice.TotalPrice, "BAM", request.CurrencyCode, ct: ct);

        invoice.CurrencyId = await _db.Currencies
            .Where(x => x.Code == conversion.To)
            .Select(x => x.Id)
            .FirstAsync(ct);

        await _db.SaveChangesAsync(ct);
    }
}
