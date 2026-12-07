namespace HackerNews.Core.Entities;

/// <summary>
/// A Hacker News story, already mapped to the domain model.
/// Immutable so that a cached snapshot can be shared safely between concurrent requests.
/// </summary>
public sealed record Story(
    int Id,
    string Title,
    string? Url,
    string Author,
    DateTimeOffset Time,
    int Score,
    int CommentCount);
