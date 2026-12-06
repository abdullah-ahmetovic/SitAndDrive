using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirmId).IsRequired();

        builder.Property(x => x.Amount)
            .HasPrecision(Transaction.Constraints.AmountPrecision, Transaction.Constraints.AmountScale);
        builder.Property(x => x.AmountInBase)
            .HasPrecision(Transaction.Constraints.AmountPrecision, Transaction.Constraints.AmountScale);
        // decimal(18,6) like the exchange rate list, so the saved rate is exactly the one that was applied.
        builder.Property(x => x.ExchangeRate)
            .HasPrecision(Transaction.Constraints.RatePrecision, Transaction.Constraints.RateScale);

        builder.Property(x => x.Reason).HasMaxLength(Transaction.Constraints.ReasonMaxLength);

        // An invoice has at most one payment, also when two requests arrive at the same moment (Type 0 = Payment).
        builder.HasIndex(x => x.InvoiceId)
            .IsUnique()
            .HasFilter("[Type] = 0 AND [IsDeleted] = 0")
            .HasDatabaseName(Transaction.Constraints.OnePaymentIndexName);

        builder.HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Invoice)
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}