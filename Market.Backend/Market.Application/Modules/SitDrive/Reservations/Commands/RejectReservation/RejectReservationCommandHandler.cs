using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.RejectReservation;

public sealed class RejectReservationCommandHandler : IRequestHandler<RejectReservationCommand>
{
    private readonly IAppDbContext _db;

    public RejectReservationCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(RejectReservationCommand request, CancellationToken ct)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Reservation was not found.");

        if (reservation.Status != ReservationStatus.Pending)
            throw new MarketConflictException("Only a pending reservation can be rejected.");

        reservation.Status = ReservationStatus.Rejected;

        await _db.SaveChangesAsync(ct);
    }
}
