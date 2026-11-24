using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Cars.Queries;

public static class CarAvailabilityExtensions
{
    /// <summary>
    /// Keeps active cars that have no reservation overlapping the period.
    /// The return day is free, so a new rental can start on the day another one ends.
    /// Pending reservations block the car too, so two customers cannot ask for the same dates.
    /// Rejected, cancelled and completed reservations no longer hold the car.
    /// </summary>
    public static IQueryable<Car> AvailableBetween(this IQueryable<Car> cars, DateTime from, DateTime to) =>
        cars.Where(car => car.Status == EntityStatus.Active
            && !car.Reservations.Any(r =>
                (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
                && r.PlannedPickupDate < to
                && r.PlannedPickupDate.AddDays(
                    r.DaysCount + r.Extensions.Where(e => e.IsApproved).Sum(e => e.AdditionalDays)) > from));
}
