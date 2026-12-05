using Market.Domain.Common;
using Market.Domain.Entities.Finance;

namespace Market.Domain.SitDrive.Entities;

public sealed class Invoice : BaseEntity, ITenant, IVersioned
{
    public int FirmId { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = default!;

    public decimal BasePrice { get; set; }
    public int DaysUsed { get; set; }
    public decimal Discount { get; set; }

    public decimal TotalPrice { get; set; }

    public DateTime IssuedAt { get; set; }

    /// <summary>
    /// Currency the customer pays in. The invoice amounts stay in KM, and the amount in this currency
    /// is calculated with the rate valid at the moment of payment. It can be changed only before the payment.
    /// </summary>
    public int CurrencyId { get; set; } = CurrencyEntity.BaseCurrencyId;
    public CurrencyEntity Currency { get; set; } = default!;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    public int Version { get; set; }
}