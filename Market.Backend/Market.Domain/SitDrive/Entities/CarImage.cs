using Market.Domain.Common;

namespace Market.Domain.SitDrive.Entities;

/// <summary>
/// A photo of a car. The file itself is kept by the file storage; this row keeps its name and data.
/// </summary>
public class CarImage : BaseEntity, ITenant
{
    public int FirmId { get; set; }

    public int CarId { get; set; }
    public Car Car { get; set; } = default!;

    /// <summary>Name of the file in the storage: a new GUID with the extension of the image type.</summary>
    public string StoredFileName { get; set; } = default!;

    /// <summary>The name the file had on the admin's computer, only for information.</summary>
    public string OriginalFileName { get; set; } = default!;

    public string ContentType { get; set; } = default!;
    public long SizeBytes { get; set; }

    /// <summary>The image shown on the car card and first in the gallery. A car has at most one.</summary>
    public bool IsMain { get; set; }

    /// <summary>
    /// Limits shared by the EF configuration, the validator and the handlers.
    /// </summary>
    public static class Constraints
    {
        public const int StoredFileNameMaxLength = 100;
        public const int OriginalFileNameMaxLength = 255;
        public const int ContentTypeMaxLength = 50;
        public const long MaxSizeBytes = 5 * 1024 * 1024;
        public const int MaxImagesPerCar = 10;

        /// <summary>Allowed image types and the extension the stored file gets.</summary>
        public static readonly IReadOnlyDictionary<string, string> Extensions = new Dictionary<string, string>
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp"
        };
    }
}
