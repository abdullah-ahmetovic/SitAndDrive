using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Infrastructure.Database.Seeders;

/// <summary>
/// Demo rentals for the Development environment, so every screen can be tried on the first start.
/// Without them nothing could be closed, paid or refunded on day one: a new reservation starts tomorrow
/// at the earliest and a rental is closed only from its pickup day. The dates are counted from the BiH day
/// of the first start. Only a database without reservations gets them, so they never mix with real data.
/// </summary>
public static class DemoDataSeeder
{
    private const int FirmId = 1001;
    private const string CustomerEmail = "customer@sitdrive.ba";
    private const string AdminEmail = "admin@sitdrive.ba";

    // Cars from the migration (StaticDataSeeder).
    private const int Golf = 5001, Bmw = 5002, Mercedes = 5003, Audi = 5004, Corolla = 5005, Civic = 5006;

    public static async Task SeedAsync(DatabaseContext context, TimeProvider clock)
    {
        if (await context.Reservations.IgnoreQueryFilters().AnyAsync())
            return;

        var customer = await context.Customers.Include(x => x.Person).FirstOrDefaultAsync(x => x.Person.Email == CustomerEmail);
        var admin = await context.Employees.FirstOrDefaultAsync(x => x.Person.Email == AdminEmail);
        var eur = await context.Currencies.FirstOrDefaultAsync(x => x.Code == "EUR");
        var prices = await context.Cars.ToDictionaryAsync(x => x.Id, x => x.DailyPrice);
        var carInfo = (await context.Cars
                .Select(x => new { x.Id, Name = x.Manufacturer.Name + " " + x.CarModel.Name, x.LicensePlate })
                .ToListAsync())
            .ToDictionary(x => x.Id);

        int[] cars = [Golf, Bmw, Mercedes, Audi, Corolla, Civic];
        if (customer is null || admin is null || eur is null || !cars.All(prices.ContainsKey))
            return;

        int customerId = customer.Id, adminId = admin.Id;
        var customerName = customer.Person.FirstName + " " + customer.Person.LastName;
        var today = clock.GetLocalNow().Date; // the calendar day in BiH

        // A moment on a day counted from today, at the given hour in BiH, saved in UTC like every moment.
        DateTime At(int day, int hour) =>
            TimeZoneInfo.ConvertTimeToUtc(today.AddDays(day).AddHours(hour), clock.LocalTimeZone);

        Reservation NewReservation(int carId, int pickupDay, int days, ReservationStatus status) => new()
        {
            FirmId = FirmId,
            CarId = carId,
            CustomerId = customerId,
            // Booked a week before pickup, but never later than three days ago.
            ReservationDate = At(Math.Min(pickupDay - 7, -3), 10),
            PlannedPickupDate = today.AddDays(pickupDay),
            DaysCount = days,
            DailyPrice = prices[carId],
            Status = status
        };

        Reservation Approved(int carId, int pickupDay, int days, ReservationStatus status = ReservationStatus.Approved)
        {
            var reservation = NewReservation(carId, pickupDay, days, status);
            reservation.ApprovedAtUtc = At(Math.Min(pickupDay - 5, -2), 12);
            reservation.ApprovedByEmployeeId = adminId;
            return reservation;
        }

        // A closed rental, billed and paid the same way as CloseReservation and PayInvoice do it.
        Invoice Completed(int carId, int pickupDay, int days, int daysUsed, decimal discount,
            CurrencyEntity? currency, PaymentMethod method, long? approvalNumber)
        {
            var reservation = Approved(carId, pickupDay, days, ReservationStatus.Completed);
            reservation.ActualReturnDate = today.AddDays(pickupDay + daysUsed);
            var basePrice = daysUsed * reservation.DailyPrice;
            var total = basePrice - discount;
            var paidAt = At(pickupDay + daysUsed, 11);

            // The invoice is in KM; a payment in EUR uses the fixed rate and is rounded like the converter does.
            var rate = currency is null ? 1m : ExchangeRateEntity.EurRateToBam;
            var amount = currency is null ? total : Math.Round(total / rate, 2, MidpointRounding.AwayFromZero);

            var invoice = new Invoice
            {
                FirmId = FirmId,
                Reservation = reservation,
                CarName = carInfo[carId].Name,
                LicensePlate = carInfo[carId].LicensePlate,
                CustomerName = customerName,
                BasePrice = basePrice,
                DaysUsed = daysUsed,
                Discount = discount,
                TotalPrice = total,
                IssuedAt = paidAt,
                CurrencyId = currency?.Id ?? CurrencyEntity.BaseCurrencyId
            };

            invoice.Transactions.Add(new Transaction
            {
                FirmId = FirmId,
                Type = TransactionType.Payment,
                CurrencyId = invoice.CurrencyId,
                Amount = amount,
                ExchangeRate = rate,
                AmountInBase = total,
                PaidAt = paidAt,
                PaymentMethod = method,
                ApprovalNumber = approvalNumber
            });

            context.Invoices.Add(invoice);
            return invoice;
        }

        // Finished rentals in the last three months, so the dashboard has revenue by month.
        Completed(Audi, -95, 3, 3, 0m, null, PaymentMethod.Card, 482915);

        var withReview = Completed(Corolla, -62, 2, 2, 0m, null, PaymentMethod.Cash, null);
        context.CarReviews.Add(new CarReview
        {
            FirmId = FirmId,
            Reservation = withReview.Reservation,
            Rating = 5,
            Comment = "Auto čisto i ispravno, preuzimanje bez čekanja."
        });

        // Returned a day early: only the 3 used days are billed.
        Completed(Golf, -38, 4, 3, 0m, null, PaymentMethod.Cash, null);

        // Paid in EUR by card, with a discount and a partial refund in the currency and at the rate of the payment.
        var paidInEuro = Completed(Bmw, -20, 5, 4, 30m, eur, PaymentMethod.Card, 731044);
        const decimal refundInEuro = 20m;
        paidInEuro.Transactions.Add(new Transaction
        {
            FirmId = FirmId,
            Type = TransactionType.Refund,
            CurrencyId = eur.Id,
            Amount = refundInEuro,
            ExchangeRate = ExchangeRateEntity.EurRateToBam,
            AmountInBase = Math.Round(refundInEuro * ExchangeRateEntity.EurRateToBam, 2, MidpointRounding.AwayFromZero),
            PaidAt = At(-14, 9),
            PaymentMethod = PaymentMethod.Card,
            Reason = "Auto preuzeto sa zakašnjenjem, vraćen dio iznosa."
        });

        // Picked up two days ago: the administrator can close it today.
        context.Reservations.Add(Approved(Mercedes, -2, 3));

        // Waits for the administrator; the customer can still cancel it.
        context.Reservations.Add(NewReservation(Civic, 7, 3, ReservationStatus.Pending));

        var cancelled = NewReservation(Golf, 10, 2, ReservationStatus.Cancelled);
        cancelled.CancelledAtUtc = At(-1, 18);
        context.Reservations.Add(cancelled);

        // Approved, but the customer did not come: marked as not picked up, without an invoice.
        var noShow = Approved(Corolla, -6, 2, ReservationStatus.NoShow);
        noShow.NoShowAtUtc = At(-6, 16);
        context.Reservations.Add(noShow);

        var rejected = NewReservation(Bmw, -30, 2, ReservationStatus.Rejected);
        rejected.RejectedAtUtc = At(-36, 9);
        rejected.RejectedByEmployeeId = adminId;
        context.Reservations.Add(rejected);

        await context.SaveChangesAsync();
    }
}
