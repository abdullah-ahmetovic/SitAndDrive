using System.ComponentModel.DataAnnotations;

namespace Market.Shared.Options;

/// <summary>
/// "FileStorage" section: where uploaded files (car photos) are saved.
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>Folder for the files, relative to the API folder or absolute.</summary>
    [Required]
    public string RootPath { get; init; } = "Uploads";
}
