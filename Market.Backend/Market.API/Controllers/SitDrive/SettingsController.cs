using Market.Application.Modules.SitDrive.Settings.Commands.UpdateSettings;
using Market.Application.Modules.SitDrive.Settings.Queries.GetSettings;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class SettingsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SettingsDto>> Get(CancellationToken ct)
    {
        return Ok(await mediator.Send(new GetSettingsQuery(), ct));
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateSettingsCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }
}
