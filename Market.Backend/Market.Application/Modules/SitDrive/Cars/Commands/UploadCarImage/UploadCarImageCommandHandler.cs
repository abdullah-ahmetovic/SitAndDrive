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
}
