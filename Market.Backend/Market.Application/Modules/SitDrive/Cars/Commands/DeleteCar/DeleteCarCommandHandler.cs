using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Domain.SitDrive.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Commands.DeleteCar;

public sealed class DeleteCarCommandHandler : IRequestHandler<DeleteCarCommand, bool>
{
    private readonly IAppDbContext _db;

    public DeleteCarCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(DeleteCarCommand request, CancellationToken ct)
    {
        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (car is null) return false;

        // A waiting or approved rental must still be closed and billed, so its car cannot be deleted.
        var hasActiveReservations = await _db.Reservations.AnyAsync(x => x.CarId == car.Id
            && (x.Status == ReservationStatus.Pending || x.Status == ReservationStatus.Approved), ct);

        if (hasActiveReservations)
            throw new MarketConflictException("Auto ima rezervacije koje čekaju ili su odobrene, pa se ne može obrisati. Možete ga označiti kao neaktivno.");

        _db.Cars.Remove(car);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}