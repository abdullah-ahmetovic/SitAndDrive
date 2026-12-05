using Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;

namespace Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;

/// <summary>
/// Rejects every pending reservation whose pickup day (in BiH) has passed and saves the run with its result.
/// A failed run is saved too, so the administrator sees the error; the next run tries again.
/// </summary>
public sealed class RunExpiredReservationsCommandHandler(IAppDbContext db, TimeProvider clock)
    : IRequestHandler<RunExpiredReservationsCommand, JobRunDto>
{
    public async Task<JobRunDto> Handle(RunExpiredReservationsCommand request, CancellationToken ct)
    {
        var run = new BackgroundJobRun
        {
            JobName = ExpiredReservationsJob.Name,
            Trigger = request.Trigger,
            Status = JobRunStatus.Running,
            StartedAtUtc = clock.GetUtcNow().UtcDateTime
        };
        db.BackgroundJobRuns.Add(run);
        await db.SaveChangesAsync(ct);

        var expired = new List<Reservation>();
        try
        {
            var today = clock.GetLocalNow().Date; // the calendar day in BiH
            expired = await db.Reservations
                .Where(x => x.Status == ReservationStatus.Pending && x.PlannedPickupDate < today)
                .ToListAsync(ct);

            var now = clock.GetUtcNow().UtcDateTime;
            foreach (var reservation in expired)
            {
                // No employee: the system rejected it, not an administrator.
                reservation.Status = ReservationStatus.Rejected;
                reservation.RejectedAtUtc = now;
                reservation.RejectedByEmployeeId = null;
            }

            run.ProcessedCount = expired.Count;
            run.Status = JobRunStatus.Succeeded;
            run.FinishedAtUtc = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An approval at the same moment (409) or a database error: keep the reservations as they are.
            // Forget the unsaved rejections, so only the failed run itself is saved.
            foreach (var reservation in expired)
                db.Reservations.Entry(reservation).State = EntityState.Detached;

            run.Status = JobRunStatus.Failed;
            run.ProcessedCount = 0;
            run.FinishedAtUtc = clock.GetUtcNow().UtcDateTime;
            run.Error = ex.Message.Length > BackgroundJobRun.Constraints.ErrorMaxLength
                ? ex.Message[..BackgroundJobRun.Constraints.ErrorMaxLength]
                : ex.Message;
            await db.SaveChangesAsync(ct);
        }

        return JobRunDto.From(run);
    }
}
