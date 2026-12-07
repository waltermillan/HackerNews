using HackerNews.Core.Entities;

namespace HackerNews.Core.Interfaces;

/// <summary>
/// Output port to the Hacker News API.
/// </summary>
public interface IHackerNewsClient
{
    Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the story, or <c>null</c> when the item does not exist, is not a story,
    /// or has been deleted / flagged as dead.
    /// </summary>
    Task<Story?> GetStoryAsync(int id, CancellationToken cancellationToken);
}
