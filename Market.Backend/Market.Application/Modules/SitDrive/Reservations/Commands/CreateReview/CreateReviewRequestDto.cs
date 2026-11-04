namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;

public sealed class CreateReviewRequestDto
{
    public int Rating { get; init; }
    public string? Comment { get; init; }
}
