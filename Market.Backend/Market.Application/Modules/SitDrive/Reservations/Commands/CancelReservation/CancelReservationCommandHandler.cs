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

        var settings = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.FirmId == reservation.FirmId, ct)
            ?? throw new MarketNotFoundException("Application settings were not found.");

        var deadline = reservation.PlannedPickupDate.AddHours(-settings.CancellationHoursBeforePickup);

        if (_clock.GetUtcNow().UtcDateTime > deadline)
            throw new MarketBusinessRuleException(
                "reservation.cancellation_deadline",
                $"A reservation can be cancelled at most {settings.CancellationHoursBeforePickup} hours before pickup.");

        reservation.Status = ReservationStatus.Cancelled;

        await _db.SaveChangesAsync(ct);
    }
}
