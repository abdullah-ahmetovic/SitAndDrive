using Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        return Ok(await mediator.Send(new GetDashboardQuery(), ct));
    }
}
