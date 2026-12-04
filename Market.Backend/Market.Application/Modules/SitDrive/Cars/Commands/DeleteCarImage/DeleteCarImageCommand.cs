namespace Market.Application.Modules.SitDrive.Cars.Commands.DeleteCarImage;

public sealed record DeleteCarImageCommand(int CarId, int ImageId) : IRequest;
