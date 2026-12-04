namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarImageFile;

public sealed class GetCarImageFileQueryHandler : IRequestHandler<GetCarImageFileQuery, CarImageFileDto?>
{
    private readonly IAppDbContext _db;
    private readonly IFileStorage _storage;

    public GetCarImageFileQueryHandler(IAppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<CarImageFileDto?> Handle(GetCarImageFileQuery request, CancellationToken ct)
    {
        var image = await _db.CarImages
            .AsNoTracking()
            // Cars is filtered by IsDeleted, so the photos of a deleted car are no longer served.
            .Where(x => x.Id == request.ImageId && x.CarId == request.CarId && _db.Cars.Any(c => c.Id == x.CarId))
            .Select(x => new { x.StoredFileName, x.ContentType })
            .FirstOrDefaultAsync(ct);

        if (image is null)
            return null;

        var content = _storage.OpenRead(image.StoredFileName);
        return content is null ? null : new CarImageFileDto(content, image.ContentType);
    }
}
