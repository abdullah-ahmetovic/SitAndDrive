using Market.Application.Common;
using Market.Application.Modules.SitDrive.Jobs;
using Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;
using Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.JobTests;

public class ExpiredReservationsJobTests
{
    // 15 June 2030, 08:00 UTC = 10:00 in BiH (summer time).
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 6, 15, 8, 0, 0, TimeSpan.Zero));

    public ExpiredReservationsJobTests() => _clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

    private DatabaseContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new DatabaseContext(options, _clock);
    }

    private static Reservation Reservation(int id, DateTime pickup, ReservationStatus status) => new()
    {
        Id = id, FirmId = 1, CarId = 1, CustomerId = 1, PlannedPickupDate = pickup, DaysCount = 2, DailyPrice = 50m, Status = status
    };

    [Fact]
    public async Task Run_RejectsOnlyPendingReservationsWhosePickupDayHasPassed()
    {
        await using var db = NewContext();
        db.Reservations.AddRange(
            Reservation(1, new DateTime(2030, 6, 14), ReservationStatus.Pending),  // yesterday: expired
            Reservation(2, new DateTime(2030, 6, 1), ReservationStatus.Pending),   // two weeks ago: expired
            Reservation(3, new DateTime(2030, 6, 15), ReservationStatus.Pending),  // today: still waits
            Reservation(4, new DateTime(2030, 6, 20), ReservationStatus.Pending),  // future
            Reservation(5, new DateTime(2030, 6, 10), ReservationStatus.Approved)); // approved stays approved
        await db.SaveChangesAsync();

        var run = await new RunExpiredReservationsCommandHandler(db, _clock)
            .Handle(new RunExpiredReservationsCommand(JobTrigger.Manual), default);

        Assert.Equal(JobRunStatus.Succeeded, run.Status);
        Assert.Equal(2, run.ProcessedCount);
        Assert.Equal(JobTrigger.Manual, run.Trigger);

        var statuses = await db.Reservations.OrderBy(x => x.Id).Select(x => x.Status).ToListAsync();
        Assert.Equal(
            [ReservationStatus.Rejected, ReservationStatus.Rejected, ReservationStatus.Pending, ReservationStatus.Pending, ReservationStatus.Approved],
            statuses);

        var rejected = await db.Reservations.SingleAsync(x => x.Id == 1);
        Assert.Null(rejected.RejectedByEmployeeId); // rejected by the system, not by an administrator
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, rejected.RejectedAtUtc);
    }

    [Fact]
    public async Task Run_IsSavedEvenWhenNothingExpired()
    {
        await using var db = NewContext();

        await new RunExpiredReservationsCommandHandler(db, _clock)
            .Handle(new RunExpiredReservationsCommand(JobTrigger.Scheduler), default);

        var saved = await db.BackgroundJobRuns.SingleAsync();
        Assert.Equal(JobRunStatus.Succeeded, saved.Status);
        Assert.Equal(0, saved.ProcessedCount);
        Assert.NotNull(saved.FinishedAtUtc);
    }

    [Theory]
    [InlineData(21, 0, 14, 22, 5)]  // 23:00 in BiH on 14 June -> 00:05 on 15 June (22:05 UTC on 14 June)
    [InlineData(22, 3, 14, 22, 5)]  // 00:03 in BiH on 15 June -> 00:05 the same night (22:05 UTC on 14 June)
    [InlineData(22, 10, 15, 22, 5)] // 00:10 in BiH on 15 June -> 00:05 on 16 June (22:05 UTC on 15 June)
    public void NextRun_IsTheNext0005InBosnianTime(int utcHour, int utcMinute, int expectedUtcDay, int expectedUtcHour, int expectedUtcMinute)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 14, utcHour, utcMinute, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(BosniaTimeProvider.Zone);

        Assert.Equal(new DateTime(2030, 6, expectedUtcDay, expectedUtcHour, expectedUtcMinute, 0), ExpiredReservationsJob.NextRunUtc(clock));
    }

    [Fact]
    public async Task StatusScreen_ShowsNewestRunsFirstAndTheNextRun()
    {
        await using var db = NewContext();
        var handler = new RunExpiredReservationsCommandHandler(db, _clock);
        await handler.Handle(new RunExpiredReservationsCommand(JobTrigger.Scheduler), default);
        _clock.Advance(TimeSpan.FromMinutes(5));
        await handler.Handle(new RunExpiredReservationsCommand(JobTrigger.Manual), default);

        var overview = await new GetJobRunsQueryHandler(db, _clock).Handle(new GetJobRunsQuery(), default);

        Assert.Equal(2, overview.Runs.TotalItems);
        Assert.Equal(JobTrigger.Manual, overview.Runs.Items[0].Trigger);
        Assert.Equal(ExpiredReservationsJob.NextRunUtc(_clock), overview.NextRunUtc);
        Assert.Equal(DateTimeKind.Utc, overview.Runs.Items[0].StartedAtUtc.Kind); // sent with "Z"
    }
}
