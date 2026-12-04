using Market.Application.Modules.SitDrive.Lookups.Queries;
using Market.Application.Modules.SitDrive.Lookups.Queries.GetBranches;
using Market.Application.Modules.SitDrive.Lookups.Queries.GetCarModels;
using Market.Application.Modules.SitDrive.Lookups.Queries.GetManufacturers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Market.API.Controllers.SitDrive;

/// <summary>Options for the select lists in the car filters and the car form. Public like the catalogue.</summary>
[ApiController]
[Route("api/sitdrive/[controller]")]
[AllowAnonymous]
public sealed class LookupsController(IMediator mediator) : ControllerBase
{
    [HttpGet("branches")]
    public async Task<ActionResult<List<LookupItemDto>>> GetBranches(CancellationToken ct) =>
        Ok(await mediator.Send(new GetBranchesQuery(), ct));

    [HttpGet("manufacturers")]
    public async Task<ActionResult<List<LookupItemDto>>> GetManufacturers(CancellationToken ct) =>
        Ok(await mediator.Send(new GetManufacturersQuery(), ct));

    [HttpGet("car-models")]
    public async Task<ActionResult<List<CarModelLookupDto>>> GetCarModels([FromQuery] int? manufacturerId, CancellationToken ct) =>
        Ok(await mediator.Send(new GetCarModelsQuery(manufacturerId), ct));
}
