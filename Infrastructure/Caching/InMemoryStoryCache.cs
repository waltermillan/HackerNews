using HackerNews.Core.Entities;
using HackerNews.Core.Interfaces;
using HackerNews.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Caching;

/// <summary>
/// Lock-free cache: the background refresher swaps the whole snapshot atomically,
/// so readers always see a complete, sorted list and never block each other.
/// </summary>
internal sealed class InMemoryStoryCache(IOptions<HackerNewsOptions> options) : IStoryCache
{
    private readonly TaskCompletionSource _firstLoad = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private IReadOnlyList<Story>? _stories;

    public bool IsLoaded => Volatile.Read(ref _stories) is not null;

    public async Task<IReadOnlyList<Story>?> GetAsync(CancellationToken cancellationToken)
    {
        var current = Volatile.Read(ref _stories);
        if (current is not null)
        {
            return current;
        }

        try
        {
            await _firstLoad.Task.WaitAsync(options.Value.InitialLoadTimeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            return null;
        }

        return Volatile.Read(ref _stories);
    }

    public void Update(IReadOnlyList<Story> stories)
    {
        ArgumentNullException.ThrowIfNull(stories);

        Volatile.Write(ref _stories, stories);
        _firstLoad.TrySetResult();
    }
}
