namespace Market.Application.Modules.SitDrive.Cars.Commands.SetMainCarImage;

public sealed class SetMainCarImageCommandHandler : IRequestHandler<SetMainCarImageCommand>
{
    private readonly IAppDbContext _db;

    public SetMainCarImageCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(SetMainCarImageCommand request, CancellationToken ct)
    {
        var images = await _db.CarImages.Where(x => x.CarId == request.CarId).ToListAsync(ct);

        if (images.All(x => x.Id != request.ImageId))
            throw new MarketNotFoundException("Slika nije pronađena.");

        foreach (var image in images)
            image.IsMain = image.Id == request.ImageId;

        await _db.SaveChangesAsync(ct);
    }
}
