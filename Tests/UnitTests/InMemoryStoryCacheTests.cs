using HackerNews.Core.Entities;
using HackerNews.Infrastructure.Caching;
using HackerNews.Infrastructure.Options;

namespace HackerNews.Tests.UnitTests;

public class InMemoryStoryCacheTests
{
    private static readonly Story[] Snapshot =
        [new Story(1, "Story 1", null, "user1", DateTimeOffset.UnixEpoch, 10, 0)];

    private static InMemoryStoryCache CreateCache(TimeSpan initialLoadTimeout) =>
        new(Microsoft.Extensions.Options.Options.Create(new HackerNewsOptions { InitialLoadTimeout = initialLoadTimeout }));

    [Fact]
    public async Task GetAsync_ReturnsTheLatestSnapshot()
    {
        var cache = CreateCache(TimeSpan.FromSeconds(1));

        cache.Update(Snapshot);

        Assert.True(cache.IsLoaded);
        Assert.Same(Snapshot, await cache.GetAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_WaitsForTheFirstLoad()
    {
        var cache = CreateCache(TimeSpan.FromSeconds(5));

        var pending = cache.GetAsync(CancellationToken.None);
        Assert.False(pending.IsCompleted);

        cache.Update(Snapshot);

        Assert.Same(Snapshot, await pending);
    }

    [Fact]
    public async Task GetAsync_ReturnsNull_WhenTheFirstLoadDoesNotArriveInTime()
    {
        var cache = CreateCache(TimeSpan.FromMilliseconds(50));

        Assert.False(cache.IsLoaded);
        Assert.Null(await cache.GetAsync(CancellationToken.None));
    }
}
