namespace Market.Application.Common;

public static class DateTimeExtensions
{
    /// <summary>
    /// Returns the value as UTC. All moments in this application are saved in UTC, so a value without time zone
    /// information (<see cref="DateTimeKind.Unspecified"/>, e.g. "2026-10-01" sent without "Z") is treated as UTC,
    /// and a local time is converted to UTC.
    /// </summary>
    public static DateTime AsUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>
    /// A moment saved in UTC as the time in the clock's local time zone (BiH in the application),
    /// e.g. 23:30 UTC on 28 February is 00:30 on 1 March here.
    /// </summary>
    public static DateTime ToLocal(this TimeProvider clock, DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc.AsUtc(), clock.LocalTimeZone);
}
