using Market.Application.Modules.SitDrive.Jobs;
using Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;
using Market.Domain.SitDrive.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Runs <see cref="ExpiredReservationsJob"/> in the background: once when the API starts (it may have been off
/// at midnight) and then every day at 00:05 BiH time.
/// </summary>
public sealed class ExpiredReservationsScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<ExpiredReservationsScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunOnceAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = ExpiredReservationsJob.NextRunUtc(clock) - clock.GetUtcNow().UtcDateTime;

            try
            {
                await Task.Delay(wait > TimeSpan.Zero ? wait : TimeSpan.Zero, clock, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return; // the API is stopping
            }

            await RunOnceAsync(stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            // A background service lives for the whole application, the DbContext only for one scope.
            await using var scope = scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var run = await mediator.Send(new RunExpiredReservationsCommand(JobTrigger.Scheduler), ct);

            logger.LogInformation("{Job}: {Status}, {Count} reservations rejected.", run.JobName, run.Status, run.ProcessedCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The expired reservations job could not run.");
        }
    }
}
