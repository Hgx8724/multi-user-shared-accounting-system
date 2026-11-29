using System.Data.Common;
using ExpenseSplit.Application.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Api.BackgroundServices;

internal sealed class LedgerDeletionWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<LedgerDeletionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var ledgerService = scope.ServiceProvider.GetRequiredService<ILedgerService>();
                var processedCount = await ledgerService.ProcessDueDeletionRequestsAsync(stoppingToken);
                if (processedCount > 0)
                {
                    logger.LogInformation("Processed {Count} due ledger deletion requests.", processedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (DbUpdateException exception)
            {
                logger.LogError(exception, "Failed to update due ledger deletion requests.");
            }
            catch (DbException exception)
            {
                logger.LogError(exception, "Database error while processing due ledger deletion requests.");
            }

            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }
}
