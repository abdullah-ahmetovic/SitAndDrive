using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.RejectReservation;

public sealed class RejectReservationCommandHandler : IRequestHandler<RejectReservationCommand>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public RejectReservationCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task Handle(RejectReservationCommand request, CancellationToken ct)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Pending)
            throw new MarketConflictException("Odbiti se može samo rezervacija koja čeka.");

        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Profil zaposlenika nije pronađen.");

        // Like an approval, a rejection records who decided and when.
        reservation.Status = ReservationStatus.Rejected;
        reservation.RejectedAtUtc = _clock.GetUtcNow().UtcDateTime;
        reservation.RejectedByEmployeeId = employee.Id;

        await _db.SaveChangesAsync(ct);
    }
}
