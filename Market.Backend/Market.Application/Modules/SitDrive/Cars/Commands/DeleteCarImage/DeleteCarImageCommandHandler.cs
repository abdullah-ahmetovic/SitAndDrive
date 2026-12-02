namespace Market.Application.Modules.SitDrive.Cars.Commands.DeleteCarImage;

public sealed class DeleteCarImageCommandHandler : IRequestHandler<DeleteCarImageCommand>
{
    private readonly IAppDbContext _db;
    private readonly IFileStorage _storage;

    public DeleteCarImageCommandHandler(IAppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task Handle(DeleteCarImageCommand request, CancellationToken ct)
    {
        var images = await _db.CarImages
            .Where(x => x.CarId == request.CarId)
            .OrderBy(x => x.Id)
            .ToListAsync(ct);

        var image = images.FirstOrDefault(x => x.Id == request.ImageId)
            ?? throw new MarketNotFoundException("Slika nije pronađena.");

        _db.CarImages.Remove(image);

        // When the main photo goes, the oldest remaining photo becomes the main one.
        if (image.IsMain)
        {
            var next = images.FirstOrDefault(x => x.Id != image.Id);
            if (next is not null)
                next.IsMain = true;
        }

        await _db.SaveChangesAsync(ct);
        _storage.Delete(image.StoredFileName);
    }
}
