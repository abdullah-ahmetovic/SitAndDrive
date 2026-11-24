namespace Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;

public sealed record CloseReservationCommand(int Id, CloseReservationRequestDto Data) : IRequest<int>;
