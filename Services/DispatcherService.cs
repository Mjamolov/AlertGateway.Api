using AlertGateway.Api.v1.Data;
using Microsoft.EntityFrameworkCore;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Background service that processes queued alert events and dispatches them via Telegram
/// </summary>
public sealed class DispatcherService : BackgroundService
{
    private readonly DispatchQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly TelegramSender _telegramSender;
    private readonly ILogger<DispatcherService> _logger;

    private const int MaxRetryAttempts = 3;
    private static readonly TimeSpan BaseRetryDelay = TimeSpan.FromSeconds(2);

    public DispatcherService(
        DispatchQueue queue,
        IServiceProvider serviceProvider,
        TelegramSender telegramSender,
        ILogger<DispatcherService> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _telegramSender = telegramSender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var workItem in _queue.ReadAllAsync(stoppingToken))
        {
            var success = await TrySendWithRetryAsync(workItem, stoppingToken);
            await UpdateAlertLogStatusAsync(workItem.LogId, success, stoppingToken);
        }
    }

    private async Task<bool> TrySendWithRetryAsync(WorkItem workItem, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                var success = await _telegramSender.SendAsync(workItem.Event, workItem.ChatIds, ct);
                if (success)
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Telegram send failed. Attempt {Attempt}/{MaxAttempts}, LogId={LogId}",
                    attempt, MaxRetryAttempts, workItem.LogId);
            }

            if (attempt < MaxRetryAttempts)
            {
                var delay = TimeSpan.FromSeconds(BaseRetryDelay.TotalSeconds * attempt);
                await Task.Delay(delay, ct);
            }
        }

        return false;
    }

    private async Task UpdateAlertLogStatusAsync(long logId, bool success, CancellationToken ct)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AlertsDb>();

            var alertLog = await db.AlertLogs.FirstOrDefaultAsync(x => x.Id == logId, ct);
            if (alertLog is not null)
            {
                alertLog.Status = success ? "delivered" : "failed";
                await db.SaveChangesAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update alert log status. LogId={LogId}", logId);
        }
    }
}