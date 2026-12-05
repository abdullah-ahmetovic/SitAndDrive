using Market.Domain.SitDrive.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Database.Configurations.SitDrive;

public sealed class BackgroundJobRunConfiguration : IEntityTypeConfiguration<BackgroundJobRun>
{
    public void Configure(EntityTypeBuilder<BackgroundJobRun> builder)
    {
        builder.ToTable("BackgroundJobRuns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobName).IsRequired().HasMaxLength(BackgroundJobRun.Constraints.JobNameMaxLength);
        builder.Property(x => x.Error).HasMaxLength(BackgroundJobRun.Constraints.ErrorMaxLength);

        // The status screen reads the newest runs first.
        builder.HasIndex(x => x.StartedAtUtc);
    }
}
