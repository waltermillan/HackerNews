namespace HackerNews.Core.Exceptions;

/// <summary>
/// Thrown when the stories have not been loaded from Hacker News yet
/// (e.g. right after start-up while Hacker News is unreachable).
/// </summary>
public sealed class StoriesUnavailableException()
    : Exception("Best stories are not available yet. Please retry in a few seconds.");
