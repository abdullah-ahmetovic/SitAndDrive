using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;

public sealed class ApproveReservationCommandHandler : IRequestHandler<ApproveReservationCommand>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public ApproveReservationCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task Handle(ApproveReservationCommand request, CancellationToken ct)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Pending)
            throw new MarketConflictException("Odobriti se može samo rezervacija koja čeka.");

        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Profil zaposlenika nije pronađen.");

        reservation.Status = ReservationStatus.Approved;
        reservation.ApprovedAtUtc = _clock.GetUtcNow().UtcDateTime;
        reservation.ApprovedByEmployeeId = employee.Id;

        await _db.SaveChangesAsync(ct);
    }
}
