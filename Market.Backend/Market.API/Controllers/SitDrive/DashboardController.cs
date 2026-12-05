using Market.Application.Abstractions;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetDashboard;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class DashboardController(IMediator mediator, IRevenueReportPdfGenerator revenueReportPdf) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        return Ok(await mediator.Send(new GetDashboardQuery(), ct));
    }

    // Payments and refunds between two days (BiH time, both included).
    [HttpGet("revenue-report")]
    public async Task<ActionResult<RevenueReportDto>> GetRevenueReport(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct)
    {
        return Ok(await mediator.Send(new GetRevenueReportQuery(from, to), ct));
    }

    [HttpGet("revenue-report/pdf")]
    public async Task<IActionResult> GetRevenueReportPdf(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct)
    {
        var report = await mediator.Send(new GetRevenueReportQuery(from, to), ct);
        return File(revenueReportPdf.Generate(report), "application/pdf",
            $"prihod-{report.From:yyyy-MM-dd}-{report.To:yyyy-MM-dd}.pdf");
    }
}
