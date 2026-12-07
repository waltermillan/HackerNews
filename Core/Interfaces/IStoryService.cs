using HackerNews.Core.Entities;

namespace HackerNews.Core.Interfaces;

public interface IStoryService
{
    /// <summary>
    /// Returns the best <paramref name="count"/> stories in descending order of score.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When count is outside 1..<see cref="StoryLimits.MaxCount"/>.</exception>
    /// <exception cref="Exceptions.StoriesUnavailableException">When no data has been loaded yet.</exception>
    Task<IReadOnlyList<Story>> GetBestStoriesAsync(int count, CancellationToken cancellationToken);
}
