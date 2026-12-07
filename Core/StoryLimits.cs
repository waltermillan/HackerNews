namespace HackerNews.Core;

public static class StoryLimits
{
    /// <summary>
    /// The Hacker News "beststories" endpoint returns at most 200 ids,
    /// so a caller can never ask for more than this.
    /// </summary>
    public const int MaxCount = 200;
}
