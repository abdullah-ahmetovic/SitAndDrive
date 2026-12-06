using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.MarkNoShow;

/// <summary>
/// The customer did not come for an approved car. The admin closes the reservation without an invoice,
/// so the car is free again and the reservation does not stay "approved" forever.
/// </summary>
public sealed class MarkNoShowCommandHandler : IRequestHandler<MarkNoShowCommand>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public MarkNoShowCommandHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task Handle(MarkNoShowCommand request, CancellationToken ct)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Approved)
            throw new MarketConflictException("Kao nepreuzeta se može označiti samo odobrena rezervacija.");

        // Before the pickup day the customer can still come (or cancel the reservation).
        var today = _clock.GetLocalNow().Date; // the calendar day in BiH
        if (reservation.PlannedPickupDate.Date > today)
            throw new MarketBusinessRuleException(
                "reservation.pickup_not_reached",
                "Rezervacija se može označiti kao nepreuzeta tek od dana preuzimanja.");

        reservation.Status = ReservationStatus.NoShow;
        reservation.NoShowAtUtc = _clock.GetUtcNow().UtcDateTime;

        await _db.SaveChangesAsync(ct);
    }
}
