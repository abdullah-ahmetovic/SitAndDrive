using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CancelReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.RejectReservation;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
public sealed class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ReservationsController(IMediator mediator) => _mediator = mediator;

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet]
    public async Task<ActionResult<PageResult<ReservationListItemDto>>> GetReservations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] ReservationStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] DateTime? pickupFrom = null,
        [FromQuery] DateTime? pickupTo = null,
        CancellationToken ct = default)
    {
        var query = new GetReservationsQuery(
            Paging: new PageRequest { Page = page, PageSize = pageSize },
            Status: status,
            Search: search,
            PickupFrom: pickupFrom,
            PickupTo: pickupTo);

        return Ok(await _mediator.Send(query, ct));
    }

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpGet("mine")]
    public async Task<ActionResult<PageResult<ReservationListItemDto>>> GetMyReservations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = new GetMyReservationsQuery(new PageRequest { Page = page, PageSize = pageSize });
        return Ok(await _mediator.Send(query, ct));
    }

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpPost]
    public async Task<ActionResult<int>> CreateReservation(
        [FromBody] CreateReservationCommand command,
        CancellationToken ct = default)
    {
        var id = await _mediator.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, id);
    }

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> CancelReservation([FromRoute] int id, CancellationToken ct = default)
    {
        await _mediator.Send(new CancelReservationCommand(id), ct);
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> ApproveReservation([FromRoute] int id, CancellationToken ct = default)
    {
        await _mediator.Send(new ApproveReservationCommand(id), ct);
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> RejectReservation([FromRoute] int id, CancellationToken ct = default)
    {
        await _mediator.Send(new RejectReservationCommand(id), ct);
        return NoContent();
    }
}
