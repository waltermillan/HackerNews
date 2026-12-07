using HackerNews.Core.Interfaces;
using HackerNews.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Caching;

/// <summary>
/// Background service that keeps the story snapshot fresh. This is the only component that
/// talks to Hacker News, so the number of outgoing calls is fixed (about 201 per refresh interval)
/// no matter how many requests the API receives.
/// </summary>
internal sealed class StoryCacheRefresher(
    IServiceScopeFactory scopeFactory,
    IStoryCache cache,
    IOptions<HackerNewsOptions> options,
    ILogger<StoryCacheRefresher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IReadOnlyList<Core.Entities.Story>? lastSnapshot = null;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // A new scope per refresh: typed HttpClients are short-lived by design
                // and must not be captured by a singleton.
                using var scope = scopeFactory.CreateScope();
                var loader = scope.ServiceProvider.GetRequiredService<BestStoriesLoader>();

                lastSnapshot = await loader.LoadAsync(lastSnapshot, stoppingToken);
                cache.Update(lastSnapshot);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Keep serving the previous snapshot; try again on the next tick.
                logger.LogError(ex, "Refreshing best stories failed");
            }

            var delay = cache.IsLoaded ? options.Value.RefreshInterval : options.Value.InitialRetryDelay;

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
