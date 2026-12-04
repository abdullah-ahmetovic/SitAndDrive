namespace Market.Application.Modules.SitDrive.Cars.Commands.UploadCarImage;

public sealed class UploadCarImageCommandHandler : IRequestHandler<UploadCarImageCommand, int>
{
    private readonly IAppDbContext _db;
    private readonly IFileStorage _storage;

    public UploadCarImageCommandHandler(IAppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<int> Handle(UploadCarImageCommand request, CancellationToken ct)
    {
        var car = await _db.Cars.FirstOrDefaultAsync(x => x.Id == request.CarId, ct)
            ?? throw new MarketNotFoundException("Auto nije pronađeno.");

        var count = await _db.CarImages.CountAsync(x => x.CarId == car.Id, ct);
        if (count >= CarImage.Constraints.MaxImagesPerCar)
            throw new MarketConflictException($"Auto može imati najviše {CarImage.Constraints.MaxImagesPerCar} slika.");

        // The browser only claims the type, so the first bytes of the file are checked too.
        if (!await LooksLikeImageAsync(request.Content, request.ContentType, ct))
            throw new MarketBusinessRuleException("cars.image.content", "Fajl nije ispravna slika JPG, PNG ili WEBP.");

        // The stored name never comes from the user, so it cannot point outside the storage folder.
        var storedFileName = Guid.NewGuid().ToString("N") + CarImage.Constraints.Extensions[request.ContentType];
        await _storage.SaveAsync(storedFileName, request.Content, ct);

        var image = new CarImage
        {
            FirmId = car.FirmId,
            CarId = car.Id,
            StoredFileName = storedFileName,
            OriginalFileName = Path.GetFileName(request.FileName),
            ContentType = request.ContentType,
            SizeBytes = request.Length,
            // The first photo of a car becomes its main photo.
            IsMain = count == 0
        };

        _db.CarImages.Add(image);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            // No row without a file and no file without a row.
            _storage.Delete(storedFileName);
            throw;
        }

        return image.Id;
    }

    /// <summary>Checks the file signature ("magic bytes") of JPG, PNG and WEBP, then rewinds the stream.</summary>
    private static async Task<bool> LooksLikeImageAsync(Stream content, string contentType, CancellationToken ct)
    {
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var n = await content.ReadAsync(header.AsMemory(read), ct);
            if (n == 0) break;
            read += n;
        }

        if (content.CanSeek)
            content.Position = 0;

        return contentType switch
        {
            "image/jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/webp" => read >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
