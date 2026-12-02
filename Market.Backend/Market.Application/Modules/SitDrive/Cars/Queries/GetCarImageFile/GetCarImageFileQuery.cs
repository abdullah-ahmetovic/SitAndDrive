namespace Market.Application.Modules.SitDrive.Cars.Queries.GetCarImageFile;

/// <summary>The file of one car photo, or null when the photo or its file does not exist.</summary>
public sealed record GetCarImageFileQuery(int CarId, int ImageId) : IRequest<CarImageFileDto?>;

public sealed record CarImageFileDto(Stream Content, string ContentType);
