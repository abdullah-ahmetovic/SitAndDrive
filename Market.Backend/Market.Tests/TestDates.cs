namespace Market.Tests;

/// <summary>
/// Dates for reservations in the integration tests, counted from today. A reservation can be made at most
/// 365 days ahead, and one customer cannot hold two active reservations on the same days, so each test class
/// uses its own window of days.
/// </summary>
internal static class TestDates
{
    public static string Day(int daysFromToday) => DateTime.UtcNow.Date.AddDays(daysFromToday).ToString("yyyy-MM-dd");
}
