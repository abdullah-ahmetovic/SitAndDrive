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
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Pending)
            throw new MarketConflictException("Odbiti se može samo rezervacija koja čeka.");

        reservation.Status = ReservationStatus.Rejected;

        await _db.SaveChangesAsync(ct);
    }
}
