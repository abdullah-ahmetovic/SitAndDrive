using Market.Application.Modules.SitDrive.Cars.Queries;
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

        // The situation can change while a reservation waits, so it is checked again before approval.
        var today = _clock.GetLocalNow().Date; // the calendar day in BiH
        if (reservation.PlannedPickupDate.Date < today)
            throw new MarketBusinessRuleException(
                "reservation.pickup_passed",
                "Datum preuzimanja je prošao, pa se rezervacija ne može odobriti.");

        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == reservation.CarId && x.Status == EntityStatus.Active, ct)
            ?? throw new MarketBusinessRuleException(
                "reservation.car_not_offered",
                "Auto više nije u ponudi, pa se rezervacija ne može odobriti.");

        // Two approved reservations must never hold the same car on the same day. An earlier rental that is
        // past its return day and not closed holds the car too: the car has not come back yet.
        var end = reservation.PlannedPickupDate.AddDays(reservation.DaysCount);
        var other = await _db.Reservations
            .Where(x => x.Id != reservation.Id && x.CarId == reservation.CarId && x.Status == ReservationStatus.Approved)
            .Where(CarAvailabilityExtensions.HoldsCar(reservation.PlannedPickupDate, end, today))
            .Select(x => new { x.Id, ReturnDate = x.PlannedPickupDate.AddDays(x.DaysCount) })
            .FirstOrDefaultAsync(ct);

        if (other is not null && other.ReturnDate < today)
            throw new MarketConflictException(
                $"Auto još nije vraćeno iz najma #{other.Id} (povratak {other.ReturnDate:dd.MM.yyyy.}). " +
                "Zatvorite taj najam ili ga označite kao nepreuzet, pa onda odobrite ovu rezervaciju.");

        if (other is not null)
            throw new MarketConflictException("Auto je za te datume već odobreno drugoj rezervaciji.");

        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Profil zaposlenika nije pronađen.");

        reservation.Status = ReservationStatus.Approved;
        reservation.ApprovedAtUtc = _clock.GetUtcNow().UtcDateTime;
        reservation.ApprovedByEmployeeId = employee.Id;
        // Two admins approving two reservations for the same car and days at the same moment:
        // both change this car's row, so only the first approval is saved and the second gets 409.
        _db.Cars.MarkChanged(car);

        await _db.SaveChangesAsync(ct);
    }
}
