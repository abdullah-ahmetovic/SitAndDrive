namespace Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;

public sealed record CreateReservationCommand(int CarId, DateTime PickupDate, DateTime ReturnDate)
    : IRequest<int>;
