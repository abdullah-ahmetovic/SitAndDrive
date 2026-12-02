namespace Market.Application.Modules.SitDrive.Cars.Commands.SetMainCarImage;

/// <summary>Makes one photo the main photo of its car; the others stop being main.</summary>
public sealed record SetMainCarImageCommand(int CarId, int ImageId) : IRequest;
