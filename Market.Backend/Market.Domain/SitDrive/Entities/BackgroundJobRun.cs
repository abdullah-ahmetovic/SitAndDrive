using Market.Domain.Common;
using Market.Domain.SitDrive.Enums;

namespace Market.Domain.SitDrive.Entities;

/// <summary>
/// One run of a background job, so the administrator can see when it ran, how it ended and what it did.
/// </summary>
public sealed class BackgroundJobRun : BaseEntity
{
    public string JobName { get; set; } = string.Empty;
    public JobTrigger Trigger { get; set; }
    public JobRunStatus Status { get; set; } = JobRunStatus.Running;

    public DateTime StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }

    /// <summary>How many rows the run changed (e.g. rejected reservations).</summary>
    public int ProcessedCount { get; set; }

    public string? Error { get; set; }

    public static class Constraints
    {
        public const int JobNameMaxLength = 100;
        public const int ErrorMaxLength = 1000;
    }
}
