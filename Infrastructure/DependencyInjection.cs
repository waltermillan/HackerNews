using HackerNews.Core.Interfaces;
using HackerNews.Infrastructure.Caching;
using HackerNews.Infrastructure.Clients;
using HackerNews.Infrastructure.HealthChecks;
using HackerNews.Infrastructure.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<HackerNewsOptions>()
            .Bind(configuration.GetSection(HackerNewsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IHackerNewsClient, HackerNewsClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<HackerNewsOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl);
            })
            .AddStandardResilienceHandler();

        services.AddSingleton<IStoryCache, InMemoryStoryCache>();
        services.AddTransient<BestStoriesLoader>();
        services.AddHostedService<StoryCacheRefresher>();

        services.AddHealthChecks()
            .AddCheck<StoryCacheHealthCheck>("story-cache");

        return services;
    }
}
