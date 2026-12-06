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
        var refundedAmount = refunds.Sum(x => x.Amount);
        var refundableAmount = payment.Amount - refundedAmount;

        if (request.Data.Amount > refundableAmount)
            throw new MarketConflictException(
                $"Može se vratiti najviše {refundableAmount:N2}, koliko je ostalo od uplate.");

        // Rule: the money goes back in the currency it was paid in and with the rate of the payment,
        // so the customer gets back exactly what was paid and neither side gains on a rate change.
        var amountInBase = RefundInBase(payment, refundedAmount, request.Data.Amount, refunds.Sum(x => x.AmountInBase));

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

    /// <summary>
    /// The KM amount of a refund, counted for ALL refunds together and in proportion to the payment:
    /// KM refunded so far after this refund = payment KM * (refunded so far + this refund) / paid amount,
    /// rounded once. This refund gets the difference to the KM already saved for earlier refunds.
    /// Rounding each small refund on its own could add up to more KM than the payment (and leave the last
    /// refund negative); this way the KM grows with every refund, never goes over the payment, and the last
    /// refund ends exactly at the payment's KM.
    /// Example: 10.00 EUR paid = 19.56 KM. Refunds of 0.01 EUR: each is 0.0196 KM, rounded alone 0.02 KM, so
    /// 1000 of them would be 20.00 KM. Counted together, after 1000 refunds it is exactly 19.56 KM.
    /// </summary>
    public static decimal RefundInBase(Transaction payment, decimal refundedBefore, decimal amount, decimal refundedInBaseBefore)
    {
        var totalInBase = Math.Round(
            payment.AmountInBase * (refundedBefore + amount) / payment.Amount, 2, MidpointRounding.AwayFromZero);

        return totalInBase - refundedInBaseBefore;
    }
}
