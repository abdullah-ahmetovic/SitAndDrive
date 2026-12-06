using Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;
using Microsoft.Extensions.Logging;

namespace Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;

/// <summary>
/// Rejects every pending reservation whose pickup day (in BiH) has passed and saves the run with its result.
/// A failed run is saved too, so the administrator sees it; the next run tries again.
/// </summary>
public sealed class RunExpiredReservationsCommandHandler(
    IAppDbContext db,
    TimeProvider clock,
    ILogger<RunExpiredReservationsCommandHandler> logger)
    : IRequestHandler<RunExpiredReservationsCommand, JobRunDto>
{
    /// <summary>What the administrator sees for a failed run; the technical details go only to the log.</summary>
    public const string FailedMessage = "Pokretanje nije uspjelo. Rezervacije nisu mijenjane, a sljedeće pokretanje pokušava ponovo.";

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
        catch (OperationCanceledException)
        {
            // The API is stopping: the run did not finish, so it is saved as interrupted, not left "Running".
            // CancellationToken.None, because the request token is already cancelled.
            Finish(run, expired, JobRunStatus.Interrupted, error: null);
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            // An approval at the same moment (409) or a database error: keep the reservations as they are.
            // The technical message goes to the log; the administrator gets a clear sentence.
            logger.LogError(ex, "The expired reservations job (run {RunId}) failed.", run.Id);
            Finish(run, expired, JobRunStatus.Failed, FailedMessage);
            await db.SaveChangesAsync(ct);
        }

        return JobRunDto.From(run);
    }

    private void Finish(BackgroundJobRun run, List<Reservation> expired, JobRunStatus status, string? error)
    {
        // Forget the unsaved rejections, so only the run itself is saved.
        foreach (var reservation in expired)
            db.Reservations.Entry(reservation).State = EntityState.Detached;

        run.Status = status;
        run.ProcessedCount = 0;
        run.FinishedAtUtc = clock.GetUtcNow().UtcDateTime;
        run.Error = error;
    }
}
