using System;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

public sealed class QuarantineCleanupWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<QuarantineCleanupWorker> _logger;

    public QuarantineCleanupWorker(IServiceProvider serviceProvider, ILogger<QuarantineCleanupWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("QuarantineCleanupWorker started. Checking for expired quarantined content every hour.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var moderationService = scope.ServiceProvider.GetRequiredService<IContentModerationService>();
                var purgedCount = await moderationService.PurgeExpiredQuarantinedItemsAsync(stoppingToken);

                if (purgedCount > 0)
                {
                    _logger.LogInformation("QuarantineCleanupWorker purged {Count} expired items.", purgedCount);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error occurred during quarantine cleanup cycle.");
            }

            // Run check once every 1 hour (or 15 mins)
            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
