namespace Market.Application.Modules.SitDrive.Jobs;

/// <summary>
/// The daily job that rejects pending reservations whose pickup day has passed:
/// nobody approved them in time, so the car must not stay held for them.
/// </summary>
public static class ExpiredReservationsJob
{
    public const string Name = "Odbijanje isteklih rezervacija";

    /// <summary>The job runs every day at 00:05 in BiH, just after the day changes.</summary>
    public static readonly TimeSpan RunAt = new(0, 5, 0);

    /// <summary>The next moment the scheduler starts the job, in UTC.</summary>
    public static DateTime NextRunUtc(TimeProvider clock)
    {
        var localNow = clock.GetLocalNow().DateTime;
        var next = localNow.Date + RunAt;

        if (next <= localNow)
            next = next.AddDays(1);

        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(next, DateTimeKind.Unspecified), clock.LocalTimeZone);
    }
}
