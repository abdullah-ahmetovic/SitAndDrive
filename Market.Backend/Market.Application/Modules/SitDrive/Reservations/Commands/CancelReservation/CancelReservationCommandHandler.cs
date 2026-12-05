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

        // The pickup date is a calendar day in BiH, so "now" is the time in BiH as well:
        // the pickup day starts at 00:00 here, not at 00:00 UTC.
        var now = _clock.GetLocalNow().DateTime;

        if (now >= reservation.PlannedPickupDate)
            throw new MarketBusinessRuleException(
                "reservation.pickup_passed",
                "Rezervacija se može otkazati samo prije preuzimanja.");

        var settings = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.FirmId == reservation.FirmId, ct)
            ?? throw new MarketNotFoundException("Postavke aplikacije nisu pronađene.");

        var lateFrom = reservation.PlannedPickupDate.AddHours(-settings.CancellationHoursBeforePickup);

        // A late cancellation is still allowed, the admin only sees that it was late.
        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAtUtc = _clock.GetUtcNow().UtcDateTime;
        reservation.IsLateCancellation = now > lateFrom;

        await _db.SaveChangesAsync(ct);
    }
}
