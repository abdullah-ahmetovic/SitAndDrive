namespace Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;

public sealed class PayInvoiceCommandHandler : IRequestHandler<PayInvoiceCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly ICurrencyConverter _converter;
    private readonly TimeProvider _clock;

    public PayInvoiceCommandHandler(IAppDbContext db, ICurrencyConverter converter, TimeProvider clock)
    {
        _db = db;
        _converter = converter;
        _clock = clock;
    }

    public async Task<int> Handle(PayInvoiceCommand request, CancellationToken ct)
    {
        var invoice = await _db.Invoices
            .Include(x => x.Currency)
            .FirstOrDefaultAsync(x => x.ReservationId == request.ReservationId, ct)
            ?? throw new MarketNotFoundException("Račun nije pronađen.");

        var isPaid = await _db.Transactions
            .AnyAsync(x => x.InvoiceId == invoice.Id && x.Type == TransactionType.Payment, ct);

        if (isPaid)
            throw new MarketConflictException("Račun je već plaćen.");

        var now = _clock.GetUtcNow().UtcDateTime;

        // Rule: the invoice is in KM, and the customer pays the KM total in the chosen currency with the rate
        // valid at the moment of payment. The converter rounds the amount to 2 decimals (AwayFromZero).
        var conversion = await _converter.ConvertAsync(invoice.TotalPrice, "BAM", invoice.Currency.Code, now, ct);

        // The admin confirms the amount shown on the screen. If the currency or the rate changed after the
        // invoice was opened, the amount is different now: nothing is saved and the admin must look again.
        if (!string.Equals(invoice.Currency.Code, request.Data.ExpectedCurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new MarketBusinessRuleException("invoice.currency_changed",
                $"Valuta računa je u međuvremenu promijenjena u {invoice.Currency.Code}. Osvježite račun i potvrdite novi iznos.");

        if (conversion.ConvertedAmount != request.Data.ExpectedAmount)
            throw new MarketBusinessRuleException("invoice.amount_changed",
                $"Iznos za plaćanje je sada {conversion.ConvertedAmount:N2} {invoice.Currency.Code} (promijenio se kurs). Osvježite račun i potvrdite novi iznos.");

        // A very high rate could round a positive invoice down to 0.00: that would be a payment of nothing.
        if (invoice.TotalPrice > 0 && conversion.ConvertedAmount <= 0)
            throw new MarketBusinessRuleException("invoice.amount_zero",
                $"Iznos u valuti {invoice.Currency.Code} bi bio 0,00. Izaberite drugu valutu.");

        var payment = new Transaction
        {
            FirmId = invoice.FirmId,
            InvoiceId = invoice.Id,
            Type = TransactionType.Payment,
            CurrencyId = invoice.CurrencyId,
            Amount = conversion.ConvertedAmount,
            ExchangeRate = conversion.ToRateToBase, // KM for 1 unit of the payment currency
            AmountInBase = invoice.TotalPrice,
            PaidAt = now,
            PaymentMethod = request.Data.PaymentMethod,
            ApprovalNumber = request.Data.ApprovalNumber
        };

        _db.Transactions.Add(payment);
        // The currency was read from this invoice, so a currency change at the same moment gets 409.
        _db.Invoices.MarkChanged(invoice);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsSecondPayment(ex))
        {
            // Another request paid the invoice in the meantime: the unique index allows only one payment.
            // Any other database error is not caught here and goes to the global exception handler.
            throw new MarketConflictException("Račun je već plaćen.");
        }

        return payment.Id;
    }

    /// <summary>
    /// True only when the one-payment-per-invoice unique index stopped the save. SQL Server names the index
    /// in its message ("... with unique index 'IX_Transactions_InvoiceId_OnePayment' ...").
    /// </summary>
    private static bool IsSecondPayment(DbUpdateException ex) =>
        ex is not DbUpdateConcurrencyException
        && (ex.InnerException?.Message ?? ex.Message).Contains(Transaction.Constraints.OnePaymentIndexName, StringComparison.Ordinal);
}
