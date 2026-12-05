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
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
        {
            // Another request paid the invoice in the meantime: the unique index allows only one payment.
            throw new MarketConflictException("Račun je već plaćen.");
        }

        return payment.Id;
    }
}
