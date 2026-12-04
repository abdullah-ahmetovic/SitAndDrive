using Market.Application.Common;
using Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;
using Market.Application.Modules.SitDrive.Cars.Commands.DeleteCar;
using Market.Application.Modules.SitDrive.Cars.Commands.DeleteCarImage;
using Market.Application.Modules.SitDrive.Cars.Commands.ImportCars;
using Market.Application.Modules.SitDrive.Cars.Queries.ExportCars;
using Market.Application.Modules.SitDrive.Cars.Commands.SetMainCarImage;
using Market.Application.Modules.SitDrive.Cars.Commands.UploadCarImage;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarImageFile;
using Market.Application.Modules.SitDrive.Cars.Commands.PatchCar;
using Market.Application.Modules.SitDrive.Cars.Commands.UpdateCar;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarAvailability;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Domain.SitDrive.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
public sealed class CarsController : ControllerBase
{
    private readonly IMediator _mediator;
    public CarsController(IMediator mediator) => _mediator = mediator;
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PageResult<CarListItemDto>>> GetCars(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool includeTotal = true,
        [FromQuery] int? branchId = null,
        [FromQuery] int? manufacturerId = null,
        [FromQuery] int? carModelId = null,
        [FromQuery] int? yearFrom = null,
        [FromQuery] int? yearTo = null,
        [FromQuery] decimal? priceFrom = null,
        [FromQuery] decimal? priceTo = null,
        [FromQuery] EntityStatus? status = null,
        [FromQuery] DateTime? availableFrom = null,
        [FromQuery] DateTime? availableTo = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false,
        CancellationToken ct = default)
    {
        var query = new GetCarsQuery(
            Paging: new PageRequest
            {
                Page = page,
                PageSize = pageSize
            },
            BranchId: branchId,
            ManufacturerId: manufacturerId,
            CarModelId: carModelId,
            YearFrom: yearFrom,
            YearTo: yearTo,
            PriceFrom: priceFrom,
            PriceTo: priceTo,
            Status: status,
            AvailableFrom: availableFrom,
            AvailableTo: availableTo,
            SortBy: sortBy,
            SortDescending: sortDescending
        );

        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CarDetailsDto>> GetCarById([FromRoute] int id, CancellationToken ct = default)
    {
        var dto = await _mediator.Send(new GetCarByIdQuery(id), ct);
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/availability")]
    public async Task<ActionResult<CarAvailabilityDto>> GetCarAvailability(
        [FromRoute] int id,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct = default)
    {
        var dto = await _mediator.Send(new GetCarAvailabilityQuery(id, from, to), ct);
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost]
    public async Task<ActionResult<int>> CreateCar([FromBody] CreateCarRequestDto request, CancellationToken ct = default)
    {
        try
        {
            var id = await _mediator.Send(new CreateCarCommand(request), ct);
            return CreatedAtAction(nameof(GetCarById), new { id }, id);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCar([FromRoute] int id, [FromBody] UpdateCarRequestDto request, CancellationToken ct = default)
    {
        try
        {
            var ok = await _mediator.Send(new UpdateCarCommand(id, request), ct);
            if (!ok) return NotFound();
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> PatchCar(int id, [FromBody] PatchCarRequestDto request, CancellationToken ct = default)
    {
        try
        {
            var ok = await _mediator.Send(new PatchCarCommand(id, request), ct);
            if (!ok) return NotFound();
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCar([FromRoute] int id, CancellationToken ct = default)
    {
        var ok = await _mediator.Send(new DeleteCarCommand(id), ct);
        if (!ok) return NotFound();
        return NoContent();
    }

    /// <summary>All cars as a CSV file (";" between fields, decimal comma), for Excel.</summary>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet("export")]
    public async Task<IActionResult> ExportCars(CancellationToken ct = default)
    {
        var csv = await _mediator.Send(new ExportCarsQuery(), ct);
        return File(csv, "text/csv", "automobili.csv");
    }

    /// <summary>Adds cars from a CSV file in the export format (multipart form field "file").</summary>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("import")]
    public async Task<ActionResult<ImportCarsResultDto>> ImportCars(IFormFile? file, CancellationToken ct = default)
    {
        if (file is null)
            return BadRequest(new { message = "Odaberite CSV fajl." });

        await using var content = file.OpenReadStream();
        return Ok(await _mediator.Send(new ImportCarsCommand(content, file.Length), ct));
    }

    /// <summary>Uploads one photo (multipart form field "file"). Returns the id of the new image.</summary>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/images")]
    public async Task<ActionResult<int>> UploadImage([FromRoute] int id, IFormFile? file, CancellationToken ct = default)
    {
        if (file is null)
            return BadRequest(new { message = "Odaberite sliku." });

        await using var content = file.OpenReadStream();
        var imageId = await _mediator.Send(new UploadCarImageCommand(id, file.FileName, file.ContentType, file.Length, content), ct);
        return Ok(imageId);
    }

    /// <summary>The photo file, public like the car catalogue.</summary>
    [AllowAnonymous]
    [HttpGet("{id:int}/images/{imageId:int}")]
    public async Task<IActionResult> GetImage([FromRoute] int id, [FromRoute] int imageId, CancellationToken ct = default)
    {
        var image = await _mediator.Send(new GetCarImageFileQuery(id, imageId), ct);
        if (image is null) return NotFound();
        return File(image.Content, image.ContentType);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:int}/images/{imageId:int}/main")]
    public async Task<IActionResult> SetMainImage([FromRoute] int id, [FromRoute] int imageId, CancellationToken ct = default)
    {
        await _mediator.Send(new SetMainCarImageCommand(id, imageId), ct);
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id:int}/images/{imageId:int}")]
    public async Task<IActionResult> DeleteImage([FromRoute] int id, [FromRoute] int imageId, CancellationToken ct = default)
    {
        await _mediator.Send(new DeleteCarImageCommand(id, imageId), ct);
        return NoContent();
    }


}