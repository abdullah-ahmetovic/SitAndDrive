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
            ?? throw new MarketNotFoundException("Reservation was not found.");

        if (reservation.Status != ReservationStatus.Pending && reservation.Status != ReservationStatus.Approved)
            throw new MarketConflictException("Only a pending or approved reservation can be cancelled.");

        var now = _clock.GetUtcNow().UtcDateTime;

        if (now >= reservation.PlannedPickupDate)
            throw new MarketBusinessRuleException(
                "reservation.pickup_passed",
                "A reservation can be cancelled only before pickup.");

        var settings = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.FirmId == reservation.FirmId, ct)
            ?? throw new MarketNotFoundException("Application settings were not found.");

        var refundDeadline = reservation.PlannedPickupDate.AddHours(-settings.CancellationHoursBeforePickup);

        // A late cancellation is still allowed, but the customer loses the advance.
        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAtUtc = now;
        reservation.IsAdvanceRefundable = now <= refundDeadline;

        await _db.SaveChangesAsync(ct);
    }
}
