namespace Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;

public sealed class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public RefundPaymentCommandHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<int> Handle(RefundPaymentCommand request, CancellationToken ct)
    {
        var invoice = await _db.Invoices
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.ReservationId == request.ReservationId, ct)
            ?? throw new MarketNotFoundException("Račun nije pronađen.");

        var payment = invoice.Transactions.FirstOrDefault(x => x.Type == TransactionType.Payment)
            ?? throw new MarketConflictException("Račun nije plaćen, pa nema šta da se vrati.");

        var refunds = invoice.Transactions.Where(x => x.Type == TransactionType.Refund).ToList();
        var refundableAmount = payment.Amount - refunds.Sum(x => x.Amount);
        var refundableInBase = payment.AmountInBase - refunds.Sum(x => x.AmountInBase);

        if (request.Data.Amount > refundableAmount)
            throw new MarketConflictException(
                $"Može se vratiti najviše {refundableAmount:N2}, jer je ostatak uplate već vraćen.");

        // Rule: the money goes back in the currency it was paid in and with the rate of the payment,
        // so the customer gets back exactly what was paid and neither side gains on a rate change.
        // The last refund takes the KM that is left, so rounding never leaves a few fenings behind.
        var amountInBase = request.Data.Amount == refundableAmount
            ? refundableInBase
            : Math.Round(request.Data.Amount * payment.ExchangeRate, 2, MidpointRounding.AwayFromZero);

        var refund = new Transaction
        {
            FirmId = invoice.FirmId,
            InvoiceId = invoice.Id,
            Type = TransactionType.Refund,
            CurrencyId = payment.CurrencyId,
            Amount = request.Data.Amount,
            ExchangeRate = payment.ExchangeRate,
            AmountInBase = amountInBase,
            PaidAt = _clock.GetUtcNow().UtcDateTime,
            // Cash goes back as cash, and a card payment is returned to the same card.
            PaymentMethod = payment.PaymentMethod,
            Reason = request.Data.Reason.Trim()
        };

        _db.Transactions.Add(refund);
        // The refundable amount was read from this invoice, so a second refund at the same moment gets 409.
        _db.Invoices.MarkChanged(invoice);
        await _db.SaveChangesAsync(ct);

        return refund.Id;
    }
}
