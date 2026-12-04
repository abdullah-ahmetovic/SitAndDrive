namespace Market.Application.Modules.SitDrive.Cars.Commands.UploadCarImage;

/// <summary>Adds a photo to a car. Returns the id of the new image.</summary>
public sealed record UploadCarImageCommand(int CarId, string FileName, string ContentType, long Length, Stream Content)
    : IRequest<int>;
