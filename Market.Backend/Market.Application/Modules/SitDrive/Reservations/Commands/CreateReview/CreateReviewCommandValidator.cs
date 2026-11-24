using Market.Domain.SitDrive.Entities;

namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;

public sealed class CreateReviewCommandValidator
    : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);

        RuleFor(x => x.Data.Rating)
            .InclusiveBetween(CarReview.Constraints.MinRating, CarReview.Constraints.MaxRating)
            .WithMessage($"Ocjena mora biti između {CarReview.Constraints.MinRating} i {CarReview.Constraints.MaxRating}.");

        RuleFor(x => x.Data.Comment)
            .MaximumLength(CarReview.Constraints.CommentMaxLength)
            .WithMessage($"Komentar može imati najviše {CarReview.Constraints.CommentMaxLength} znakova.");
    }
}
