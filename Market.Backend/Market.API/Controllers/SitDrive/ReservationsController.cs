using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
public sealed class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ReservationsController(IMediator mediator) => _mediator = mediator;

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpPost]
    public async Task<ActionResult<int>> CreateReservation(
        [FromBody] CreateReservationCommand command,
        CancellationToken ct = default)
    {
        var id = await _mediator.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, id);
    }
}
