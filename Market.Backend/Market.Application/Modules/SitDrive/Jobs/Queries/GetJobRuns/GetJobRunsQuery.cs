namespace Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;

public sealed class GetJobRunsQuery : IRequest<JobsOverviewDto>
{
    public PageRequest Paging { get; init; } = new();

    /// <summary>Optional filter by the result of the run.</summary>
    public JobRunStatus? Status { get; init; }
}
