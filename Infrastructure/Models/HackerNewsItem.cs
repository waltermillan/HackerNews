namespace HackerNews.Infrastructure.Models;

/// <summary>
/// Raw item as returned by https://hacker-news.firebaseio.com/v0/item/{id}.json.
/// Every field is optional in the Hacker News API (e.g. "Ask HN" stories have no url).
/// </summary>
internal sealed record HackerNewsItem
{
    public int Id { get; init; }
    public string? Type { get; init; }
    public string? Title { get; init; }
    public string? Url { get; init; }
    public string? By { get; init; }
    public long Time { get; init; }
    public int Score { get; init; }
    public int Descendants { get; init; }
    public bool Deleted { get; init; }
    public bool Dead { get; init; }
}
