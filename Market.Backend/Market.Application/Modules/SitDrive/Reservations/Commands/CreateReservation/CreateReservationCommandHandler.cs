using Market.Application.Modules.SitDrive.Cars.Queries;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed class CreateReservationCommandHandler : IRequestHandler<CreateReservationCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public CreateReservationCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<int> Handle(CreateReservationCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(x => x.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Profil kupca nije pronađen.");

        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == request.CarId, ct)
            ?? throw new MarketNotFoundException("Auto nije pronađeno.");

        var pickup = request.PickupDate.Date;
        var returnDate = request.ReturnDate.Date;
        var days = (returnDate - pickup).Days;

        var settings = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.FirmId == car.FirmId, ct)
            ?? throw new MarketNotFoundException("Postavke aplikacije nisu pronađene.");

        if (days < settings.MinRentalDays || days > settings.MaxRentalDays)
            throw new MarketBusinessRuleException(
                "reservation.rental_length",
                $"Najam mora trajati između {settings.MinRentalDays} i {settings.MaxRentalDays} dana.");

        // One customer drives one car at a time, so a customer cannot hold several cars for the same days.
        var hasOverlap = await _db.Reservations.AnyAsync(x =>
            x.CustomerId == customer.Id
            && (x.Status == ReservationStatus.Pending || x.Status == ReservationStatus.Approved)
            && x.PlannedPickupDate < returnDate
            && x.PlannedPickupDate.AddDays(x.DaysCount) > pickup, ct);

        if (hasOverlap)
            throw new MarketConflictException("Već imate rezervaciju koja se preklapa s ovim datumima.");

        var isAvailable = await _db.Cars
            .Where(x => x.Id == car.Id)
            .AvailableBetween(pickup, returnDate)
            .AnyAsync(ct);

        if (!isAvailable)
            throw new MarketConflictException("Auto nije slobodno za odabrane datume.");

        var reservation = new Reservation
        {
            FirmId = car.FirmId,
            CarId = car.Id,
            CustomerId = customer.Id,
            ReservationDate = _clock.GetUtcNow().UtcDateTime,
            PlannedPickupDate = pickup,
            DaysCount = days,
            DailyPrice = car.DailyPrice,
            Status = ReservationStatus.Pending
        };

        _db.Reservations.Add(reservation);
        // The free dates of the car and of the customer were checked above; two requests at the same moment
        // (a double click, two tabs) both change these rows, so only the first reservation is saved.
        _db.Cars.MarkChanged(car);
        _db.Customers.MarkChanged(customer);
        await _db.SaveChangesAsync(ct);

        return reservation.Id;
    }
}
