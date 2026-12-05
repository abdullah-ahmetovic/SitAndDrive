namespace Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;

public sealed class JobRunDto
{
    public int Id { get; init; }
    public string JobName { get; init; } = string.Empty;
    public JobTrigger Trigger { get; init; }
    public JobRunStatus Status { get; init; }
    // The database gives the moments back without a time zone; marked as UTC they are sent with "Z",
    // so the browser shows them in local time.
    private readonly DateTime _startedAtUtc;
    private readonly DateTime? _finishedAtUtc;
    public DateTime StartedAtUtc { get => _startedAtUtc; init => _startedAtUtc = value.AsUtc(); }
    public DateTime? FinishedAtUtc { get => _finishedAtUtc; init => _finishedAtUtc = value?.AsUtc(); }
    public int ProcessedCount { get; init; }
    public string? Error { get; init; }

    public static JobRunDto From(BackgroundJobRun run) => new()
    {
        Id = run.Id,
        JobName = run.JobName,
        Trigger = run.Trigger,
        Status = run.Status,
        StartedAtUtc = run.StartedAtUtc,
        FinishedAtUtc = run.FinishedAtUtc,
        ProcessedCount = run.ProcessedCount,
        Error = run.Error
    };
}

/// <summary>The status screen: when the job runs next and its runs, newest first.</summary>
public sealed class JobsOverviewDto
{
    public string JobName { get; init; } = string.Empty;
    public DateTime NextRunUtc { get; init; }
    public required PageResult<JobRunDto> Runs { get; init; }
}
