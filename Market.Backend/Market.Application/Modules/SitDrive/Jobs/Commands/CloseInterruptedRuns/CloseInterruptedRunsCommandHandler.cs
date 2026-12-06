namespace Market.Application.Modules.SitDrive.Jobs.Commands.CloseInterruptedRuns;

public sealed class CloseInterruptedRunsCommandHandler(IAppDbContext db, TimeProvider clock)
    : IRequestHandler<CloseInterruptedRunsCommand, int>
{
    public async Task<int> Handle(CloseInterruptedRunsCommand request, CancellationToken ct)
    {
        var stale = await db.BackgroundJobRuns
            .Where(x => x.Status == JobRunStatus.Running)
            .ToListAsync(ct);

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var run in stale)
        {
            run.Status = JobRunStatus.Interrupted;
            run.FinishedAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        return stale.Count;
    }
}
