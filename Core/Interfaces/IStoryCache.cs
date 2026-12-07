using HackerNews.Core.Entities;

namespace HackerNews.Core.Interfaces;

/// <summary>
/// Holds the latest snapshot of best stories, already sorted by score (descending).
/// </summary>
public interface IStoryCache
{
    bool IsLoaded { get; }

    /// <summary>
    /// Returns the current snapshot. If nothing has been loaded yet, waits for the first load
    /// up to a configured timeout and returns <c>null</c> if it is still not available.
    /// </summary>
    Task<IReadOnlyList<Story>?> GetAsync(CancellationToken cancellationToken);

    void Update(IReadOnlyList<Story> stories);
}
