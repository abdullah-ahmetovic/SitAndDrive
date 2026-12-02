namespace Market.Application.Abstractions;

/// <summary>
/// Saves, reads and deletes uploaded files. The folder comes from the "FileStorage" configuration,
/// so the handlers do not know where or how the files are kept.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string fileName, Stream content, CancellationToken ct);

    /// <summary>Opens the file for reading, or returns null when it does not exist.</summary>
    Stream? OpenRead(string fileName);

    void Delete(string fileName);
}
