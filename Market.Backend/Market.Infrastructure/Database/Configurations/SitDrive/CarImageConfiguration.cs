using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class CarImageConfiguration : IEntityTypeConfiguration<CarImage>
{
    public void Configure(EntityTypeBuilder<CarImage> builder)
    {
        builder.ToTable("CarImages");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirmId).IsRequired();
        builder.Property(x => x.StoredFileName).HasMaxLength(CarImage.Constraints.StoredFileNameMaxLength).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(CarImage.Constraints.OriginalFileNameMaxLength).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(CarImage.Constraints.ContentTypeMaxLength).IsRequired();

        builder.HasIndex(x => x.StoredFileName).IsUnique();

        builder.HasOne(x => x.Car)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.CarId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
