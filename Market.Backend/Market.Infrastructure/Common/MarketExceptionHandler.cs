using FluentValidation;
using Market.Application.Common.Exceptions;
using Market.Shared.Dtos;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Market.Infrastructure.Common;

/// <summary>
/// Global exception handler for unhandled exceptions.
/// Every error reaches the client in the same ErrorDto format (code, message, traceId).
/// </summary>
public sealed class MarketExceptionHandler(
    ILogger<MarketExceptionHandler> logger,
    IHostEnvironment env
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        // If the response has already started, let it bubble up
        if (ctx.Response.HasStarted)
        {
            logger.LogWarning(ex, "Response already started, letting the exception bubble.");
            return false;
        }

        var traceId = Activity.Current?.Id ?? ctx.TraceIdentifier;

        var user = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";

        // A rejected request (validation, not found, business rule, a concurrent change) is expected, so it is a warning;
        // only an unexpected exception is an error.
        if (ex is MarketNotFoundException or MarketConflictException or MarketBusinessRuleException or ValidationException
            or MarketUnauthorizedException or DbUpdateConcurrencyException || IsDuplicate(ex))
            logger.LogWarning("Request rejected: {Message} Path: {Path}, Method: {Method}, TraceId: {TraceId}, User: {User}",
                ex.Message, ctx.Request.Path, ctx.Request.Method, traceId, user);
        else
            logger.LogError(ex, "Unhandled exception. Path: {Path}, Method: {Method}, TraceId: {TraceId}, User: {User}",
                ctx.Request.Path, ctx.Request.Method, traceId, user);


        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = ex switch
        {
            MarketNotFoundException => StatusCodes.Status404NotFound,
            MarketUnauthorizedException => StatusCodes.Status401Unauthorized,
            MarketConflictException or MarketBusinessRuleException => StatusCodes.Status409Conflict,
            DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
            _ when IsDuplicate(ex) => StatusCodes.Status409Conflict,
            ValidationException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

        var error = BuildErrorDto(ex, env.IsDevelopment(), traceId);

        await ctx.Response.WriteAsJsonAsync(error, cancellationToken: ct);
        return true; // prevents rethrowing the exception
    }

    // SQL Server errors 2601 and 2627: a row with the same value already exists in a unique index.
    private static bool IsDuplicate(Exception ex) =>
        ex is DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } };

    private static ErrorDto BuildErrorDto(Exception ex, bool isDev, string traceId)
    {
        string code = "internal.error";
        string message = "Došlo je do greške. Pokušajte ponovo.";

        switch (ex)
        {
            case MarketNotFoundException:
                code = "not_found";
                message = ex.Message;
                break;

            case MarketUnauthorizedException:
                code = "unauthorized";
                message = ex.Message;
                break;

            case MarketConflictException:
                code = "conflict";
                message = ex.Message;
                break;

            case MarketBusinessRuleException rule:
                code = rule.Code; // e.g. "reservation.rental_length"
                message = ex.Message;
                break;

            // Two requests changed the same row at the same moment and this one saved second (see IVersioned).
            case DbUpdateConcurrencyException:
                code = "concurrency";
                message = "Podatke je u međuvremenu promijenio drugi zahtjev. Osvježite stranicu i pokušajte ponovo.";
                break;

            // A unique index refused a second row, e.g. two reviews of one rental sent at the same moment.
            case DbUpdateException when IsDuplicate(ex):
                code = "duplicate";
                message = "Isti podatak je upravo spremljen u drugom zahtjevu. Osvježite stranicu i pokušajte ponovo.";
                break;

            case ValidationException vex:
                code = "validation.error";
                // Only the messages, because the property names are English names from the code.
                message = "Neispravan unos: " + string.Join(" ", vex.Errors.Select(e => e.ErrorMessage).Distinct());
                break;
        }

        return new ErrorDto
        {
            Code = code,
            Message = message,
            TraceId = traceId,
            Details = isDev ? ex.ToString() : null // stack trace only in Development environment
        };
    }
}
