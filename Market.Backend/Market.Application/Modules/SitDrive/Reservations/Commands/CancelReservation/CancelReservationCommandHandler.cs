using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CancelReservation;

public sealed class CancelReservationCommandHandler : IRequestHandler<CancelReservationCommand>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public CancelReservationCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task Handle(CancelReservationCommand request, CancellationToken ct)
    {
        // Another customer's reservation looks missing, so nobody can probe which ids exist.
        var reservation = await _db.Reservations.FirstOrDefaultAsync(
                x => x.Id == request.Id && x.Customer.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Pending && reservation.Status != ReservationStatus.Approved)
            throw new MarketConflictException("Otkazati se može samo rezervacija koja čeka ili je odobrena.");

        var now = _clock.GetUtcNow().UtcDateTime;

        if (now >= reservation.PlannedPickupDate)
            throw new MarketBusinessRuleException(
                "reservation.pickup_passed",
                "Rezervacija se može otkazati samo prije preuzimanja.");

        var settings = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.FirmId == reservation.FirmId, ct)
            ?? throw new MarketNotFoundException("Postavke aplikacije nisu pronađene.");

        var lateFrom = reservation.PlannedPickupDate.AddHours(-settings.CancellationHoursBeforePickup);

        // A late cancellation is still allowed, the admin only sees that it was late.
        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAtUtc = now;
        reservation.IsLateCancellation = now > lateFrom;

        await _db.SaveChangesAsync(ct);
    }
}
