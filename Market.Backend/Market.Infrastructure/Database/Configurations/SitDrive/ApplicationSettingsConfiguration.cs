using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class ApplicationSettingsConfiguration : IEntityTypeConfiguration<ApplicationSettings>
{
    public void Configure(EntityTypeBuilder<ApplicationSettings> builder)
    {
        builder.ToTable("ApplicationSettings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirmId).IsRequired();

        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.CompanyId).IsUnique();

        builder.HasOne(x => x.Company)
            .WithOne()
            .HasForeignKey<ApplicationSettings>(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
