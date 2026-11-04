namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;

public sealed record CreateReviewCommand(int ReservationId, CreateReviewRequestDto Data) : IRequest<int>;
