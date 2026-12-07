using System.ComponentModel.DataAnnotations;

namespace HackerNews.Infrastructure.Options;

public sealed class HackerNewsOptions
{
    public const string SectionName = "HackerNews";

    [Required, Url]
    public string BaseUrl { get; set; } = "https://hacker-news.firebaseio.com/v0/";

    /// <summary>How often the snapshot of best stories is rebuilt in the background.</summary>
    [Range(typeof(TimeSpan), "00:00:05", "1.00:00:00")]
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Delay before retrying when the first load fails (no data to serve yet).</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan InitialRetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>How long a request waits for the first load before returning 503.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan InitialLoadTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Maximum number of simultaneous item requests sent to Hacker News.</summary>
    [Range(1, 50)]
    public int MaxConcurrency { get; set; } = 10;
}
