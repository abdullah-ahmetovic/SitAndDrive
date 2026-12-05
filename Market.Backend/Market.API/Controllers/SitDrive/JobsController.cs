using Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;
using Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class JobsController(IMediator mediator) : ControllerBase
{
    /// <summary>The next scheduled run and the past runs, newest first.</summary>
    [HttpGet]
    public async Task<ActionResult<JobsOverviewDto>> Get([FromQuery] GetJobRunsQuery query, CancellationToken ct)
    {
        return Ok(await mediator.Send(query, ct));
    }

    /// <summary>Starts the expired reservations job now, without waiting for midnight.</summary>
    [HttpPost("expired-reservations/run")]
    public async Task<ActionResult<JobRunDto>> RunExpiredReservations(CancellationToken ct)
    {
        return Ok(await mediator.Send(new RunExpiredReservationsCommand(JobTrigger.Manual), ct));
    }
}
