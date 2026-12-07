using System.Collections.Concurrent;
using HackerNews.Core;
using HackerNews.Core.Entities;
using HackerNews.Core.Interfaces;
using HackerNews.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Caching;

/// <summary>
/// Builds a full snapshot of the best stories: fetches the ids, downloads the details
/// with a bounded degree of parallelism and sorts them by score.
/// </summary>
internal sealed class BestStoriesLoader(
    IHackerNewsClient client,
    IOptions<HackerNewsOptions> options,
    ILogger<BestStoriesLoader> logger)
{
    /// <param name="previous">
    /// The last good snapshot. If a single item fails to download, its previous version is kept
    /// instead of dropping the story from the ranking.
    /// </param>
    public async Task<IReadOnlyList<Story>> LoadAsync(IReadOnlyList<Story>? previous, CancellationToken cancellationToken)
    {
        var ids = (await client.GetBestStoryIdsAsync(cancellationToken))
            .Distinct()
            .Take(StoryLimits.MaxCount)
            .ToArray();

        if (ids.Length == 0)
        {
            return [];
        }

        var previousById = previous?.ToDictionary(s => s.Id) ?? [];
        var stories = new ConcurrentBag<Story>();
        var failures = 0;

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = options.Value.MaxConcurrency,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(ids, parallelOptions, async (id, token) =>
        {
            try
            {
                var story = await client.GetStoryAsync(id, token);
                if (story is not null)
                {
                    stories.Add(story);
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                Interlocked.Increment(ref failures);
                logger.LogWarning(ex, "Could not load story {StoryId}", id);

                if (previousById.TryGetValue(id, out var stale))
                {
                    stories.Add(stale);
                }
            }
        });

        if (failures == ids.Length)
        {
            throw new InvalidOperationException($"All {ids.Length} story requests to Hacker News failed.");
        }

        logger.LogInformation("Loaded {Count} best stories ({Failures} failed)", stories.Count, failures);

        return stories
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Id)
            .ToArray();
    }
}
