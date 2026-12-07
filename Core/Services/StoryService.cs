using HackerNews.Core.Entities;
using HackerNews.Core.Exceptions;
using HackerNews.Core.Interfaces;

namespace HackerNews.Core.Services;

/// <summary>
/// Serves requests from the in-memory snapshot only: a request never calls Hacker News,
/// so the load on Hacker News does not depend on how many requests this API receives.
/// </summary>
public sealed class StoryService(IStoryCache cache) : IStoryService
{
    public async Task<IReadOnlyList<Story>> GetBestStoriesAsync(int count, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, StoryLimits.MaxCount);

        var stories = await cache.GetAsync(cancellationToken)
                      ?? throw new StoriesUnavailableException();

        // The snapshot is already sorted by score, so taking the first n is enough.
        return stories.Take(count).ToArray();
    }
}
