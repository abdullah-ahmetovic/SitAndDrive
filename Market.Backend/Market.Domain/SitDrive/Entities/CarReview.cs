using Market.Domain.Common;

namespace Market.Domain.SitDrive.Entities;

public sealed class CarReview : BaseEntity, ITenant
{
    public int FirmId { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = default!;

    public int Rating { get; set; }
    public string? Comment { get; set; }

    /// <summary>
    /// Limits shared by the EF configuration and the FluentValidation validators.
    /// </summary>
    public static class Constraints
    {
        public const int MinRating = 1;
        public const int MaxRating = 5;
        public const int CommentMaxLength = 500;
    }
}
