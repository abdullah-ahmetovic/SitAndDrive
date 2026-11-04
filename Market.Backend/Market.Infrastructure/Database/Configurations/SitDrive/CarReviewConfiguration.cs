using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class CarReviewConfiguration : IEntityTypeConfiguration<CarReview>
{
    public void Configure(EntityTypeBuilder<CarReview> builder)
    {
        builder.ToTable("CarReviews");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirmId).IsRequired();
        builder.Property(x => x.Rating).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(CarReview.Constraints.CommentMaxLength);

        // One review per rental, enforced by the database as well.
        builder.HasIndex(x => x.ReservationId).IsUnique();

        builder.HasOne(x => x.Reservation)
            .WithOne(x => x.Review)
            .HasForeignKey<CarReview>(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
