using HackerNews.Core;
using HackerNews.Core.Entities;
using HackerNews.Core.Exceptions;
using HackerNews.Core.Interfaces;
using HackerNews.Core.Services;

namespace HackerNews.Tests.UnitTests;

public class StoryServiceTests
{
    private sealed class StubCache(IReadOnlyList<Story>? stories) : IStoryCache
    {
        public bool IsLoaded => stories is not null;
        public Task<IReadOnlyList<Story>?> GetAsync(CancellationToken cancellationToken) => Task.FromResult(stories);
        public void Update(IReadOnlyList<Story> newStories) => throw new NotSupportedException();
    }

    private static readonly Story[] SortedSnapshot = Enumerable.Range(1, 5)
        .Select(i => new Story(i, $"Story {i}", null, "user", DateTimeOffset.UnixEpoch, 100 - i, 0))
        .ToArray();

    [Fact]
    public async Task GetBestStoriesAsync_ReturnsTheFirstNStoriesOfTheSnapshot()
    {
        var service = new StoryService(new StubCache(SortedSnapshot));

        var stories = await service.GetBestStoriesAsync(3, CancellationToken.None);

        Assert.Equal(new[] { 1, 2, 3 }, stories.Select(s => s.Id));
    }

    [Fact]
    public async Task GetBestStoriesAsync_ReturnsEverything_WhenFewerStoriesThanRequestedAreAvailable()
    {
        var service = new StoryService(new StubCache(SortedSnapshot));

        var stories = await service.GetBestStoriesAsync(StoryLimits.MaxCount, CancellationToken.None);

        Assert.Equal(SortedSnapshot.Length, stories.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(StoryLimits.MaxCount + 1)]
    public async Task GetBestStoriesAsync_RejectsAnInvalidCount(int count)
    {
        var service = new StoryService(new StubCache(SortedSnapshot));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.GetBestStoriesAsync(count, CancellationToken.None));
    }

    [Fact]
    public async Task GetBestStoriesAsync_Throws_WhenNothingHasBeenLoadedYet()
    {
        var service = new StoryService(new StubCache(null));

        await Assert.ThrowsAsync<StoriesUnavailableException>(
            () => service.GetBestStoriesAsync(5, CancellationToken.None));
    }
}
