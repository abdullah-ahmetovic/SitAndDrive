using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirmId).IsRequired();

        builder.Property(x => x.CarName).HasMaxLength(Invoice.Constraints.CarNameMaxLength).IsRequired();
        builder.Property(x => x.LicensePlate).HasMaxLength(Car.Constraints.LicensePlateMaxLength).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(Invoice.Constraints.CustomerNameMaxLength).IsRequired();

        builder.Property(x => x.BasePrice).HasPrecision(18, 2);
        builder.Property(x => x.Discount).HasPrecision(18, 2);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2);

        builder.HasIndex(x => x.ReservationId).IsUnique();

        builder.Property(x => x.CurrencyId).HasDefaultValue(Market.Domain.Entities.Finance.CurrencyEntity.BaseCurrencyId);

        builder.HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Reservation)
            .WithOne(x => x.Invoice)
            .HasForeignKey<Invoice>(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Transactions)
            .WithOne(x => x.Invoice)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}