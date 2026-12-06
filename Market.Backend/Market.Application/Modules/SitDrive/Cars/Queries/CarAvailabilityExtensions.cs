using System.Linq.Expressions;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Cars.Queries;

public static class CarAvailabilityExtensions
{
    /// <summary>
    /// Keeps active cars that no reservation holds in the period (see <see cref="HoldsCar"/>).
    /// </summary>
    public static IQueryable<Car> AvailableBetween(this IQueryable<Car> cars, DateTime from, DateTime to, DateTime today)
    {
        var holdsCar = HoldsCar(from, to, today);
        return cars.Where(car => car.Status == EntityStatus.Active && !car.Reservations.AsQueryable().Any(holdsCar));
    }

    /// <summary>
    /// A reservation that holds its car in the period from - to (whole days, today = the day in BiH):
    /// <list type="bullet">
    /// <item>a pending or approved reservation whose days overlap the period. The return day is free, so a new
    /// rental can start on the day another one ends. Pending ones count too, so two customers cannot ask for the same dates;</item>
    /// <item>an approved rental that is past its planned return day and not closed: the car has not come back,
    /// so it stays taken until the admin closes the rental or marks it as not picked up.</item>
    /// </list>
    /// Rejected, cancelled, completed and not picked up reservations no longer hold the car.
    /// </summary>
    public static Expression<Func<Reservation, bool>> HoldsCar(DateTime from, DateTime to, DateTime today)
    {
        from = from.Date;
        to = to.Date;
        today = today.Date;

        return r => (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
            && r.PlannedPickupDate < to
            && (r.PlannedPickupDate.AddDays(r.DaysCount) > from
                || (r.Status == ReservationStatus.Approved && r.PlannedPickupDate.AddDays(r.DaysCount) < today));
    }
}
