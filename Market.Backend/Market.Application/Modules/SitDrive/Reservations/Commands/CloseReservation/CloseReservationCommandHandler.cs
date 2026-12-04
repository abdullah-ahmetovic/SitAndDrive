using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;

public sealed class CloseReservationCommandHandler : IRequestHandler<CloseReservationCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public CloseReservationCommandHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<int> Handle(CloseReservationCommand request, CancellationToken ct)
    {
        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Approved)
            throw new MarketConflictException("Zatvoriti se može samo odobrena rezervacija.");

        var pickup = reservation.PlannedPickupDate.Date;
        var returned = request.Data.ReturnedDate.Date;

        if (returned < pickup)
            throw new MarketBusinessRuleException(
                "reservation.return_before_pickup",
                "Datum povratka ne može biti prije datuma preuzimanja.");

        // Policy: the customer pays only the days the car was used, so an early return pays less and a late
        // return adds the extra days. A return on the pickup day still counts as 1 day.
        var daysUsed = Math.Max(1, (returned - pickup).Days);
        // The price agreed when the car was reserved, not the car's price today.
        var basePrice = daysUsed * reservation.DailyPrice;

        if (request.Data.Discount > basePrice)
            throw new MarketBusinessRuleException(
                "reservation.discount_too_high",
                "Popust ne može biti veći od osnovice.");

        var invoice = new Invoice
        {
            FirmId = reservation.FirmId,
            ReservationId = reservation.Id,
            BasePrice = basePrice,
            DaysUsed = daysUsed,
            Discount = request.Data.Discount,
            TotalPrice = basePrice - request.Data.Discount,
            IssuedAt = _clock.GetUtcNow().UtcDateTime
        };

        _db.Invoices.Add(invoice);
        reservation.Status = ReservationStatus.Completed;

        await _db.SaveChangesAsync(ct);

        return invoice.Id;
    }
}
