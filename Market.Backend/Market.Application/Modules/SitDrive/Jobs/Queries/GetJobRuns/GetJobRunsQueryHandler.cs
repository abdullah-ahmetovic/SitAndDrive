namespace Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;

public sealed class GetJobRunsQueryHandler(IAppDbContext db, TimeProvider clock)
    : IRequestHandler<GetJobRunsQuery, JobsOverviewDto>
{
    public async Task<JobsOverviewDto> Handle(GetJobRunsQuery request, CancellationToken ct)
    {
        var query = db.BackgroundJobRuns.AsNoTracking();

        if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status.Value);

        var runs = query
            .OrderByDescending(x => x.StartedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new JobRunDto
            {
                Id = x.Id,
                JobName = x.JobName,
                Trigger = x.Trigger,
                Status = x.Status,
                StartedAtUtc = x.StartedAtUtc,
                FinishedAtUtc = x.FinishedAtUtc,
                ProcessedCount = x.ProcessedCount,
                Error = x.Error
            });

        return new JobsOverviewDto
        {
            JobName = ExpiredReservationsJob.Name,
            NextRunUtc = ExpiredReservationsJob.NextRunUtc(clock),
            Runs = await PageResult<JobRunDto>.FromQueryableAsync(runs, request.Paging, ct)
        };
    }
}
