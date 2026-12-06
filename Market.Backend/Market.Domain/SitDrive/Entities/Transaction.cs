using Market.Domain.Common;
using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Enums;

namespace Market.Domain.SitDrive.Entities;

/// <summary>
/// A payment or a refund of an invoice. Each transaction keeps the currency, the amount in that currency
/// and the rate applied at that moment, so later rate changes never change a saved transaction.
/// </summary>
public sealed class Transaction : BaseEntity, ITenant
{
    public int FirmId { get; set; }

    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = default!;

    public TransactionType Type { get; set; } = TransactionType.Payment;

    public int CurrencyId { get; set; }
    public CurrencyEntity Currency { get; set; } = default!;

    /// <summary>Amount in the transaction currency.</summary>
    public decimal Amount { get; set; }

    /// <summary>Applied rate: how many KM one unit of the currency was worth (1 for KM).</summary>
    public decimal ExchangeRate { get; set; }

    /// <summary>The same amount in KM, the currency of the invoice.</summary>
    public decimal AmountInBase { get; set; }

    public DateTime PaidAt { get; set; }

    /// <summary>Approval number from the card terminal; empty for cash.</summary>
    public long? ApprovalNumber { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>Why the money was returned; only for a refund.</summary>
    public string? Reason { get; set; }

    public static class Constraints
    {
        public const int AmountPrecision = 18;
        public const int AmountScale = 2;
        public const int RatePrecision = 18;
        public const int RateScale = 6;
        public const int ReasonMaxLength = 200;

        /// <summary>The unique index that allows only one payment per invoice.</summary>
        public const string OnePaymentIndexName = "IX_Transactions_InvoiceId_OnePayment";
    }
}
