using HackerNews.Core.Interfaces;
using HackerNews.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HackerNews.Tests.IntegrationTests;

/// <summary>
/// Runs the real API pipeline in memory, replacing only the Hacker News client with a fake.
/// </summary>
internal sealed class HackerNewsApiFactory(FakeHackerNewsClient fakeClient, TimeSpan? initialLoadTimeout = null)
    : WebApplicationFactory<Program>
{
    public FakeHackerNewsClient FakeClient { get; } = fakeClient;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(config =>
        {
            var settings = new Dictionary<string, string?>();
            if (initialLoadTimeout is { } timeout)
            {
                settings["HackerNews:InitialLoadTimeout"] = timeout.ToString();
            }

            config.AddInMemoryCollection(settings);
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHackerNewsClient>();
            services.AddSingleton<IHackerNewsClient>(FakeClient);
        });
    }
}
