namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

public sealed class GetInvoiceQueryHandler : IRequestHandler<GetInvoiceQuery, InvoiceDto>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;

    public GetInvoiceQueryHandler(IAppDbContext db, IAppCurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<InvoiceDto> Handle(GetInvoiceQuery request, CancellationToken ct)
    {
        var isAdmin = _currentUser.IsAdmin;
        var userId = _currentUser.UserId;

        // Another customer's invoice looks missing, so nobody can probe which ids exist.
        return await _db.Invoices
            .AsNoTracking()
            .Where(x => x.ReservationId == request.ReservationId)
            .Where(x => isAdmin || x.Reservation.Customer.PersonId == userId)
            .Select(x => new InvoiceDto
            {
                Id = x.Id,
                ReservationId = x.ReservationId,
                CarName = x.Reservation.Car.Manufacturer.Name + " " + x.Reservation.Car.CarModel.Name,
                LicensePlate = x.Reservation.Car.LicensePlate,
                CustomerName = x.Reservation.Customer.Person.FirstName + " " + x.Reservation.Customer.Person.LastName,
                PickupDate = x.Reservation.PlannedPickupDate,
                DaysUsed = x.DaysUsed,
                BasePrice = x.BasePrice,
                Discount = x.Discount,
                TotalPrice = x.TotalPrice,
                IssuedAt = x.IssuedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException("Invoice was not found.");
    }
}
