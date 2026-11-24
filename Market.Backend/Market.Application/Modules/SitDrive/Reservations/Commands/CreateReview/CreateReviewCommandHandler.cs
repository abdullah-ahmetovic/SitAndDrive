using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;

public sealed class CreateReviewCommandHandler : IRequestHandler<CreateReviewCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;

    public CreateReviewCommandHandler(IAppDbContext db, IAppCurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(CreateReviewCommand request, CancellationToken ct)
    {
        // Another customer's reservation looks missing, so nobody can probe which ids exist.
        var reservation = await _db.Reservations
            .Include(x => x.Review)
            .FirstOrDefaultAsync(x => x.Id == request.ReservationId && x.Customer.PersonId == _currentUser.UserId, ct)
            ?? throw new MarketNotFoundException("Rezervacija nije pronađena.");

        if (reservation.Status != ReservationStatus.Completed)
            throw new MarketConflictException("Ocijeniti se može samo završen najam.");

        if (reservation.Review is not null)
            throw new MarketConflictException("Ovaj najam je već ocijenjen.");

        var comment = request.Data.Comment?.Trim();

        var review = new CarReview
        {
            FirmId = reservation.FirmId,
            ReservationId = reservation.Id,
            Rating = request.Data.Rating,
            Comment = string.IsNullOrEmpty(comment) ? null : comment
        };

        _db.CarReviews.Add(review);
        await _db.SaveChangesAsync(ct);

        return review.Id;
    }
}
