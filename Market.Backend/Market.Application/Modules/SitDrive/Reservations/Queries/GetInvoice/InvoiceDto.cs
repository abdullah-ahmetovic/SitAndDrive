using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

public sealed class InvoiceDto
{
    public int Id { get; init; }
    public int ReservationId { get; init; }

    public string CarName { get; init; } = default!;
    public string LicensePlate { get; init; } = default!;
    public string CustomerName { get; init; } = default!;

    public DateTime PickupDate { get; init; }
    public int DaysUsed { get; init; }

    public decimal BasePrice { get; init; }
    public decimal Discount { get; init; }
    public decimal TotalPrice { get; init; }

    public DateTime IssuedAt { get; init; }

    /// <summary>Currency the customer pays in, e.g. "EUR".</summary>
    public string CurrencyCode { get; init; } = default!;
    public string CurrencySymbol { get; init; } = default!;

    /// <summary>
    /// Before the payment: the total in the chosen currency with the rate valid now (it can still change).
    /// After the payment: the amount that was paid.
    /// </summary>
    public decimal? AmountDue { get; set; }

    /// <summary>KM for 1 unit of the chosen currency: valid now before the payment, applied after it.</summary>
    public decimal? RateToBase { get; set; }

    public bool IsPaid { get; init; }

    /// <summary>Money returned so far, in the payment currency.</summary>
    public decimal RefundedAmount { get; set; }

    /// <summary>What can still be returned, in the payment currency (0 before the payment).</summary>
    public decimal RefundableAmount { get; set; }

    public List<InvoiceTransactionDto> Transactions { get; init; } = new();
}

public sealed class InvoiceTransactionDto
{
    public int Id { get; init; }
    public TransactionType Type { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public long? ApprovalNumber { get; init; }
    public string CurrencyCode { get; init; } = default!;
    public decimal Amount { get; init; }
    public decimal ExchangeRate { get; init; }
    public decimal AmountInBase { get; init; }
    public DateTime PaidAt { get; init; }
    public string? Reason { get; init; }
}
