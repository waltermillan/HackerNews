using HackerNews.Core.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HackerNews.Infrastructure.HealthChecks;

/// <summary>
/// Reports Unhealthy until the first snapshot has been loaded, so a load balancer
/// does not route traffic to an instance that cannot answer yet.
/// </summary>
internal sealed class StoryCacheHealthCheck(IStoryCache cache) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(cache.IsLoaded
            ? HealthCheckResult.Healthy("Best stories loaded.")
            : HealthCheckResult.Unhealthy("Best stories not loaded yet."));
}
