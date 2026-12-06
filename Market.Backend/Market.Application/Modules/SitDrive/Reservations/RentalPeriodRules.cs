using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Reservations;

/// <summary>
/// The rules of a rental period, in one place. The car search, the availability check and the new reservation
/// use the same rules, so the search never offers dates that the reservation would then refuse.
/// Whole days are rented: only the calendar day of a date counts, the time is ignored.
/// </summary>
public static class RentalPeriodRules
{
    /// <summary>
    /// The admin approves a reservation before pickup and the customer can cancel it until the pickup day
    /// starts, so the earliest pickup is tomorrow. A reservation for today could not be cancelled at all.
    /// </summary>
    public const int MinDaysAhead = 1;

    /// <summary>A pending reservation holds the car, so it cannot be made for years ahead.</summary>
    public const int MaxDaysAhead = 365;

    public const string PickupTooEarlyMessage = "Preuzimanje je moguće najranije sutra.";
    public const string ReturnBeforePickupMessage = "Datum povratka mora biti poslije datuma preuzimanja.";
    public static readonly string PickupTooLateMessage = $"Rezervacija je moguća najviše {MaxDaysAhead} dana unaprijed.";

    /// <summary>Number of rented days: the return day is not counted.</summary>
    public static int Days(DateTime pickup, DateTime returnDate) => (returnDate.Date - pickup.Date).Days;

    /// <summary>The pickup day is between tomorrow and <see cref="MaxDaysAhead"/> days ahead (today = the day in BiH).</summary>
    public static IRuleBuilderOptions<T, DateTime> ValidPickupDay<T>(this IRuleBuilder<T, DateTime> rule, DateTime today) =>
        rule.Must(pickup => pickup.Date >= today.AddDays(MinDaysAhead)).WithMessage(PickupTooEarlyMessage)
            .Must(pickup => pickup.Date <= today.AddDays(MaxDaysAhead)).WithMessage(PickupTooLateMessage);

    /// <summary>The return is at least one day after the pickup.</summary>
    public static IRuleBuilderOptions<T, DateTime> ReturnDayAfter<T>(this IRuleBuilder<T, DateTime> rule, Func<T, DateTime> pickup) =>
        rule.Must((item, returnDate) => returnDate.Date > pickup(item).Date).WithMessage(ReturnBeforePickupMessage);

    /// <summary>The rental length set by the firm in its settings.</summary>
    public static void EnsureLength(int days, ApplicationSettings settings)
    {
        if (days < settings.MinRentalDays || days > settings.MaxRentalDays)
            throw new MarketBusinessRuleException(
                "reservation.rental_length",
                $"Najam mora trajati između {settings.MinRentalDays} i {settings.MaxRentalDays} dana.");
    }
}
