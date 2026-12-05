using Market.Application.Common;

namespace Market.Tests;

/// <summary>
/// Dates for reservations in the integration tests, counted from today. A reservation can be made at most
/// 365 days ahead, and one customer cannot hold two active reservations on the same days, so each test class
/// uses its own window of days.
/// </summary>
internal static class TestDates
{
    /// <summary>Today in BiH, the day the API counts from (between 00:00 and 01:00 here it is still yesterday in UTC).</summary>
    public static DateTime Today => new BosniaTimeProvider().GetLocalNow().Date;

    public static string Day(int daysFromToday) => Today.AddDays(daysFromToday).ToString("yyyy-MM-dd");
}
