using FluentValidation.TestHelper;
using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Cars.Commands.DeleteCarImage;
using Market.Application.Modules.SitDrive.Cars.Commands.SetMainCarImage;
using Market.Application.Modules.SitDrive.Cars.Commands.UploadCarImage;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class CarImageTests
{
    private const int FirmId = 1001;
    private const int CarId = 10;

    /// <summary>Keeps the "files" in memory, so the tests do not write to the disk.</summary>
    private sealed class FakeFileStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = new();

        public async Task SaveAsync(string fileName, Stream content, CancellationToken ct)
        {
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, ct);
            Files[fileName] = copy.ToArray();
        }

        public Stream? OpenRead(string fileName) =>
            Files.TryGetValue(fileName, out var bytes) ? new MemoryStream(bytes) : null;

        public void Delete(string fileName) => Files.Remove(fileName);
    }

    private readonly FakeFileStorage _storage = new();

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Cars.Add(new Car
        {
            Id = CarId, FirmId = FirmId, ManufacturerId = 1, CarModelId = 1,
            LicensePlate = "SA-123", Vin = "VIN-1", Color = "Crna", DailyPrice = 85m, Status = EntityStatus.Active
        });
        context.SaveChanges();

        return context;
    }

    /// <summary>The first bytes of a real file of each type, which the handler checks.</summary>
    private static byte[] Signature(string contentType) => contentType switch
    {
        "image/png" => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0],
        "image/webp" => [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8],
        _ => [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0]
    };

    private static UploadCarImageCommand Upload(string contentType = "image/jpeg", long length = 12, string fileName = "golf.jpg") =>
        new(CarId, fileName, contentType, length, new MemoryStream(Signature(contentType)));

    private Task<int> Send(DatabaseContext context, UploadCarImageCommand command) =>
        new UploadCarImageCommandHandler(context, _storage).Handle(command, CancellationToken.None);

    [Fact]
    public async Task Upload_FirstPhotoIsMainAndTheFileIsSaved()
    {
        using var context = GetInMemoryDbContext();

        var first = await Send(context, Upload());
        var second = await Send(context, Upload("image/png", fileName: "golf.png"));

        var images = await context.CarImages.OrderBy(x => x.Id).ToListAsync();
        Assert.True(images.Single(x => x.Id == first).IsMain);
        Assert.False(images.Single(x => x.Id == second).IsMain);
        Assert.EndsWith(".png", images.Single(x => x.Id == second).StoredFileName);
        Assert.Equal(FirmId, images[0].FirmId);
        Assert.Equal(2, _storage.Files.Count);
    }

    [Fact]
    public async Task Upload_MoreThanTheLimit_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        for (var i = 0; i < CarImage.Constraints.MaxImagesPerCar; i++)
            await Send(context, Upload());

        await Assert.ThrowsAsync<MarketConflictException>(() => Send(context, Upload()));
        Assert.Equal(CarImage.Constraints.MaxImagesPerCar, _storage.Files.Count);
    }

    [Fact]
    public async Task Upload_UnknownCar_IsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new UploadCarImageCommandHandler(context, _storage)
                .Handle(Upload() with { CarId = 999 }, CancellationToken.None));
    }

    [Theory]
    [InlineData("application/pdf", 100)]          // not an image
    [InlineData("image/gif", 100)]                // image type that is not allowed
    [InlineData("image/jpeg", 0)]                 // empty file
    [InlineData("image/jpeg", 5 * 1024 * 1024 + 1)] // larger than 5 MB
    public void Validator_RejectsWrongTypeOrSize(string contentType, long length)
    {
        var result = new UploadCarImageCommandValidator().TestValidate(Upload(contentType, length));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_AcceptsJpgUpToTheLimit()
    {
        var result = new UploadCarImageCommandValidator().TestValidate(Upload("image/jpeg", CarImage.Constraints.MaxSizeBytes));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task DeleteMainPhoto_TheOldestOtherPhotoBecomesMain()
    {
        using var context = GetInMemoryDbContext();
        var first = await Send(context, Upload());
        var second = await Send(context, Upload());
        var third = await Send(context, Upload());

        await new DeleteCarImageCommandHandler(context, _storage)
            .Handle(new DeleteCarImageCommand(CarId, first), CancellationToken.None);

        var images = await context.CarImages.ToListAsync();
        Assert.DoesNotContain(images, x => x.Id == first);
        Assert.True(images.Single(x => x.Id == second).IsMain);
        Assert.False(images.Single(x => x.Id == third).IsMain);
        Assert.Equal(2, _storage.Files.Count);
    }

    [Fact]
    public async Task SetMain_LeavesExactlyOneMainPhoto()
    {
        using var context = GetInMemoryDbContext();
        await Send(context, Upload());
        var second = await Send(context, Upload());

        await new SetMainCarImageCommandHandler(context)
            .Handle(new SetMainCarImageCommand(CarId, second), CancellationToken.None);

        var main = await context.CarImages.Where(x => x.IsMain).ToListAsync();
        Assert.Single(main);
        Assert.Equal(second, main[0].Id);
    }

    [Fact]
    public async Task PhotoOfAnotherCar_IsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var id = await Send(context, Upload());

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new SetMainCarImageCommandHandler(context).Handle(new SetMainCarImageCommand(999, id), CancellationToken.None));
        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new DeleteCarImageCommandHandler(context, _storage).Handle(new DeleteCarImageCommand(999, id), CancellationToken.None));
    }

    [Fact]
    public async Task Upload_FileThatIsNotReallyAnImage_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        var pdfCalledJpg = new UploadCarImageCommand(CarId, "racun.jpg", "image/jpeg", 8, new MemoryStream("%PDF-1.7"u8.ToArray()));

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Send(context, pdfCalledJpg));
        Assert.Empty(_storage.Files);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    public async Task Upload_PngAndWebpSignatures_AreAccepted(string contentType)
    {
        using var context = GetInMemoryDbContext();

        await Send(context, Upload(contentType));

        Assert.Single(_storage.Files);
    }
}
