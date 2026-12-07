using System.Net.Http.Json;
using HackerNews.Core.Entities;
using HackerNews.Core.Interfaces;
using HackerNews.Infrastructure.Models;

namespace HackerNews.Infrastructure.Clients;

/// <summary>
/// Typed HttpClient for the Hacker News API. Retries, timeouts and circuit breaker
/// are added by the resilience handler registered in <see cref="DependencyInjection"/>.
/// </summary>
internal sealed class HackerNewsClient(HttpClient httpClient) : IHackerNewsClient
{
    public async Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken)
    {
        var ids = await httpClient.GetFromJsonAsync<int[]>("beststories.json", cancellationToken);
        return ids ?? [];
    }

    public async Task<Story?> GetStoryAsync(int id, CancellationToken cancellationToken)
    {
        // Hacker News returns the literal "null" for unknown ids.
        var item = await httpClient.GetFromJsonAsync<HackerNewsItem>($"item/{id}.json", cancellationToken);

        return item is null ? null : ToStory(item);
    }

    internal static Story? ToStory(HackerNewsItem item)
    {
        if (item.Deleted || item.Dead || !string.Equals(item.Type, "story", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new Story(
            Id: item.Id,
            Title: item.Title ?? string.Empty,
            Url: string.IsNullOrWhiteSpace(item.Url) ? null : item.Url,
            Author: item.By ?? string.Empty,
            Time: DateTimeOffset.FromUnixTimeSeconds(item.Time),
            Score: item.Score,
            CommentCount: item.Descendants);
    }
}
