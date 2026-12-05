namespace Market.Application.Common;

/// <summary>
/// The system clock whose local time is the time in Bosnia and Herzegovina, wherever the server runs.
/// Moments (created, approved, paid) are saved in UTC, but calendar days (pickup, return, "today")
/// are days here, so <c>GetLocalNow()</c> gives a day that starts at 00:00 our time and not at 00:00 UTC.
/// </summary>
public sealed class BosniaTimeProvider : TimeProvider
{
    /// <summary>Europe/Sarajevo: UTC+1 in winter and UTC+2 in summer.</summary>
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");

    public override TimeZoneInfo LocalTimeZone => Zone;
}
