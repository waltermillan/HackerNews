using HackerNews.Infrastructure.Caching;
using HackerNews.Infrastructure.Options;
using HackerNews.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace HackerNews.Tests.UnitTests;

public class BestStoriesLoaderTests
{
    private static BestStoriesLoader CreateLoader(FakeHackerNewsClient client, int maxConcurrency = 10) =>
        new(client,
            Microsoft.Extensions.Options.Options.Create(new HackerNewsOptions { MaxConcurrency = maxConcurrency }),
            NullLogger<BestStoriesLoader>.Instance);

    [Fact]
    public async Task LoadAsync_SortsAllStoriesByScoreDescending()
    {
        // beststories.json is not strictly ordered by score, so the loader must sort everything.
        var client = new FakeHackerNewsClient()
            .WithStory(1, score: 100)
            .WithStory(2, score: 300)
            .WithStory(3, score: 200);

        var stories = await CreateLoader(client).LoadAsync(null, CancellationToken.None);

        Assert.Equal(new[] { 2, 3, 1 }, stories.Select(s => s.Id));
    }

    [Fact]
    public async Task LoadAsync_NeverExceedsTheConfiguredConcurrency()
    {
        var client = new FakeHackerNewsClient { ItemDelay = TimeSpan.FromMilliseconds(20) };
        for (var id = 1; id <= 50; id++) client.WithStory(id, score: id);

        var stories = await CreateLoader(client, maxConcurrency: 4).LoadAsync(null, CancellationToken.None);

        Assert.Equal(50, stories.Count);
        Assert.InRange(client.MaxInFlight, 1, 4);
    }

    [Fact]
    public async Task LoadAsync_RequestsAtMost200Items_AndIgnoresDuplicateIds()
    {
        var client = new FakeHackerNewsClient();
        for (var id = 1; id <= 250; id++) client.WithStory(id, score: id);
        client.BestIds.Insert(0, 250);

        var stories = await CreateLoader(client).LoadAsync(null, CancellationToken.None);

        Assert.Equal(200, client.ItemCalls);
        Assert.Equal(200, stories.Count);
        Assert.Equal(stories.Count, stories.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public async Task LoadAsync_SkipsAFailingItem_WhenThereIsNoPreviousVersion()
    {
        var client = new FakeHackerNewsClient().WithStory(1, 100).WithStory(2, 200);
        client.FailingIds.Add(2);

        var stories = await CreateLoader(client).LoadAsync(null, CancellationToken.None);

        Assert.Equal(new[] { 1 }, stories.Select(s => s.Id));
    }

    [Fact]
    public async Task LoadAsync_KeepsThePreviousVersionOfAFailingItem()
    {
        var client = new FakeHackerNewsClient().WithStory(1, 100).WithStory(2, 200);
        var loader = CreateLoader(client);
        var previous = await loader.LoadAsync(null, CancellationToken.None);

        client.SetScore(1, 500);
        client.FailingIds.Add(2);
        var stories = await loader.LoadAsync(previous, CancellationToken.None);

        Assert.Equal(new[] { 1, 2 }, stories.Select(s => s.Id));
        Assert.Equal(500, stories[0].Score);
        Assert.Equal(200, stories[1].Score);
    }

    [Fact]
    public async Task LoadAsync_Throws_WhenEveryItemFails()
    {
        var client = new FakeHackerNewsClient().WithStory(1, 100).WithStory(2, 200);
        client.FailingIds.UnionWith([1, 2]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateLoader(client).LoadAsync(null, CancellationToken.None));
    }

    [Fact]
    public async Task LoadAsync_PropagatesTheError_WhenTheIdsCannotBeLoaded()
    {
        var client = new FakeHackerNewsClient { FailIds = true };

        await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateLoader(client).LoadAsync(null, CancellationToken.None));
    }
}
