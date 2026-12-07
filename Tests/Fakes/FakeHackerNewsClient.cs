using System.Collections.Concurrent;
using HackerNews.Core.Entities;
using HackerNews.Core.Interfaces;

namespace HackerNews.Tests.Fakes;

/// <summary>
/// In-memory Hacker News used by unit and integration tests.
/// Records how many item requests run at the same time to verify the concurrency limit.
/// </summary>
internal sealed class FakeHackerNewsClient : IHackerNewsClient
{
    private readonly ConcurrentDictionary<int, Story> _stories = new();
    private int _inFlight;
    private int _maxInFlight;
    private int _itemCalls;
    private int _idCalls;

    public List<int> BestIds { get; } = [];
    public HashSet<int> FailingIds { get; } = [];
    public bool FailIds { get; set; }
    public TimeSpan ItemDelay { get; set; } = TimeSpan.Zero;

    public int MaxInFlight => Volatile.Read(ref _maxInFlight);
    public int ItemCalls => Volatile.Read(ref _itemCalls);
    public int IdCalls => Volatile.Read(ref _idCalls);

    public FakeHackerNewsClient WithStory(int id, int score, string? url = "https://example.com")
    {
        _stories[id] = new Story(id, $"Story {id}", url, $"user{id}", DateTimeOffset.FromUnixTimeSeconds(1_570_887_781), score, id * 2);
        BestIds.Add(id);
        return this;
    }

    public void SetScore(int id, int score) => _stories[id] = _stories[id] with { Score = score };

    public Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _idCalls);

        return FailIds
            ? Task.FromException<IReadOnlyList<int>>(new HttpRequestException("Hacker News is down"))
            : Task.FromResult<IReadOnlyList<int>>(BestIds.ToArray());
    }

    public async Task<Story?> GetStoryAsync(int id, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _itemCalls);
        var current = Interlocked.Increment(ref _inFlight);
        UpdateMax(current);

        try
        {
            if (ItemDelay > TimeSpan.Zero)
            {
                await Task.Delay(ItemDelay, cancellationToken);
            }
            else
            {
                await Task.Yield();
            }

            if (FailingIds.Contains(id))
            {
                throw new HttpRequestException($"Item {id} failed");
            }

            return _stories.GetValueOrDefault(id);
        }
        finally
        {
            Interlocked.Decrement(ref _inFlight);
        }
    }

    private void UpdateMax(int current)
    {
        int snapshot;
        do
        {
            snapshot = Volatile.Read(ref _maxInFlight);
            if (current <= snapshot) return;
        }
        while (Interlocked.CompareExchange(ref _maxInFlight, current, snapshot) != snapshot);
    }
}
