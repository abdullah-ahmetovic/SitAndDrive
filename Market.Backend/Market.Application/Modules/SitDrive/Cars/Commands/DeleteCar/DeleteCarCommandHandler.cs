using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Market.Application.Modules.SitDrive.Cars.Commands.DeleteCar;

public sealed class DeleteCarCommandHandler : IRequestHandler<DeleteCarCommand>
{
    private readonly IAppDbContext _db;

    public DeleteCarCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(DeleteCarCommand request, CancellationToken ct)
    {
        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Auto nije pronađeno.");

        // Reservations, invoices and payments are reached through their car. A deleted car would hide them
        // (the IsDeleted filter), so only a car that was never reserved can be deleted; others are set inactive.
        if (await _db.Reservations.AnyAsync(x => x.CarId == car.Id, ct))
            throw new MarketConflictException("Auto ima rezervacije, pa se ne može obrisati. Možete ga označiti kao neaktivno.");

        _db.Cars.Remove(car);
        await _db.SaveChangesAsync(ct);
    }
}