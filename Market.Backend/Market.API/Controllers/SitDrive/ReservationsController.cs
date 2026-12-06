using Market.Application.Abstractions;
using Market.Application.Modules.SitDrive.Reservations.Commands.ApproveReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CancelReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.ChangeInvoiceCurrency;
using Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReservation;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;
using Market.Application.Modules.SitDrive.Reservations.Commands.MarkNoShow;
using Market.Application.Modules.SitDrive.Reservations.Commands.PayInvoice;
using Market.Application.Modules.SitDrive.Reservations.Commands.RefundPayment;
using Market.Application.Modules.SitDrive.Reservations.Commands.RejectReservation;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;
using Market.Domain.SitDrive.Enums;

namespace Market.API.Controllers.SitDrive;

[ApiController]
[Route("api/sitdrive/[controller]")]
public sealed class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IInvoicePdfGenerator _invoicePdf;

    public ReservationsController(IMediator mediator, IInvoicePdfGenerator invoicePdf)
    {
        _mediator = mediator;
        _invoicePdf = invoicePdf;
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet]
    public async Task<ActionResult<PageResult<ReservationListItemDto>>> GetReservations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] ReservationStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] DateTime? pickupFrom = null,
        [FromQuery] DateTime? pickupTo = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false,
        CancellationToken ct = default)
    {
        var query = new GetReservationsQuery(
            Paging: new PageRequest { Page = page, PageSize = pageSize },
            Status: status,
            Search: search,
            PickupFrom: pickupFrom,
            PickupTo: pickupTo,
            SortBy: sortBy,
            SortDescending: sortDescending);

        return Ok(await _mediator.Send(query, ct));
    }

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpGet("mine")]
    public async Task<ActionResult<PageResult<ReservationListItemDto>>> GetMyReservations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] ReservationStatus? status = null,
        CancellationToken ct = default)
    {
        var query = new GetMyReservationsQuery(new PageRequest { Page = page, PageSize = pageSize }, status);
        return Ok(await _mediator.Send(query, ct));
    }

    [Authorize]
    [HttpGet("{id:int}/invoice")]
    public async Task<ActionResult<InvoiceDto>> GetInvoice([FromRoute] int id, CancellationToken ct = default)
    {
        return Ok(await _mediator.Send(new GetInvoiceQuery(id), ct));
    }

    // GetInvoiceQuery checks who may read the invoice, so the PDF follows the same rule.
    [Authorize]
    [HttpGet("{id:int}/invoice/pdf")]
    public async Task<IActionResult> GetInvoicePdf([FromRoute] int id, CancellationToken ct = default)
    {
        var invoice = await _mediator.Send(new GetInvoiceQuery(id), ct);
        return File(_invoicePdf.Generate(invoice), "application/pdf", $"racun-{invoice.ReservationId}.pdf");
    }

    // The owner of the invoice or an admin chooses the payment currency, only before the payment.
    [Authorize]
    [HttpPut("{id:int}/invoice/currency")]
    public async Task<IActionResult> ChangeInvoiceCurrency(
        [FromRoute] int id,
        [FromBody] ChangeInvoiceCurrencyRequestDto request,
        CancellationToken ct = default)
    {
        await _mediator.Send(new ChangeInvoiceCurrencyCommand(id, request.CurrencyCode), ct);
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/invoice/payments")]
    public async Task<ActionResult<int>> PayInvoice(
        [FromRoute] int id,
        [FromBody] PayInvoiceRequestDto request,
        CancellationToken ct = default)
    {
        var transactionId = await _mediator.Send(new PayInvoiceCommand(id, request), ct);
        return StatusCode(StatusCodes.Status201Created, transactionId);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/invoice/refunds")]
    public async Task<ActionResult<int>> RefundPayment(
        [FromRoute] int id,
        [FromBody] RefundPaymentRequestDto request,
        CancellationToken ct = default)
    {
        var transactionId = await _mediator.Send(new RefundPaymentCommand(id, request), ct);
        return StatusCode(StatusCodes.Status201Created, transactionId);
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

    [Authorize(Roles = nameof(UserRole.Customer))]
    [HttpPost("{id:int}/review")]
    public async Task<ActionResult<int>> CreateReview(
        [FromRoute] int id,
        [FromBody] CreateReviewRequestDto request,
        CancellationToken ct = default)
    {
        var reviewId = await _mediator.Send(new CreateReviewCommand(id, request), ct);
        return StatusCode(StatusCodes.Status201Created, reviewId);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> ApproveReservation([FromRoute] int id, CancellationToken ct = default)
    {
        await _mediator.Send(new ApproveReservationCommand(id), ct);
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/close")]
    public async Task<ActionResult<int>> CloseReservation(
        [FromRoute] int id,
        [FromBody] CloseReservationRequestDto request,
        CancellationToken ct = default)
    {
        var invoiceId = await _mediator.Send(new CloseReservationCommand(id, request), ct);
        return StatusCode(StatusCodes.Status201Created, invoiceId);
    }

    // The customer did not come for the car: closed without an invoice.
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/no-show")]
    public async Task<IActionResult> MarkNoShow([FromRoute] int id, CancellationToken ct = default)
    {
        await _mediator.Send(new MarkNoShowCommand(id), ct);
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
