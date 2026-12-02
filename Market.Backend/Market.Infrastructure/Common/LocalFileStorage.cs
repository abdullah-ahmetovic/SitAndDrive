using Market.Application.Abstractions;
using Market.Shared.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Common;

/// <summary>
/// Keeps uploaded files in a folder on the server's disk ("FileStorage:RootPath").
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment env)
    {
        _root = Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.RootPath));
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string fileName, Stream content, CancellationToken ct)
    {
        await using var file = File.Create(PathOf(fileName));
        await content.CopyToAsync(file, ct);
    }

    public Stream? OpenRead(string fileName)
    {
        var path = PathOf(fileName);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(string fileName)
    {
        var path = PathOf(fileName);
        if (File.Exists(path))
            File.Delete(path);
    }

    /// <summary>Only a plain file name is accepted, so a name like "..\appsettings.json" cannot leave the folder.</summary>
    private string PathOf(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName))
            throw new ArgumentException("Invalid file name.", nameof(fileName));

        return Path.Combine(_root, fileName);
    }
}
