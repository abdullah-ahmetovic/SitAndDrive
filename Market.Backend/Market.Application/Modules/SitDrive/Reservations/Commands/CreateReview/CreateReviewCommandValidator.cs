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
            .WithMessage($"Rating must be between {CarReview.Constraints.MinRating} and {CarReview.Constraints.MaxRating}.");

        RuleFor(x => x.Data.Comment)
            .MaximumLength(CarReview.Constraints.CommentMaxLength)
            .WithMessage($"Comment can be at most {CarReview.Constraints.CommentMaxLength} characters long.");
    }
}
