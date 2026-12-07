using System.Text.Json.Serialization;
using HackerNews.Core.Entities;

namespace HackerNews.API.Dtos;

/// <summary>
/// Response contract required by the assessment:
/// title, uri, postedBy, time (ISO 8601), score, commentCount.
/// </summary>
public sealed record StoryDto(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("uri")] string? Uri,
    [property: JsonPropertyName("postedBy")] string PostedBy,
    [property: JsonPropertyName("time")] DateTimeOffset Time,
    [property: JsonPropertyName("score")] int Score,
    [property: JsonPropertyName("commentCount")] int CommentCount)
{
    public static StoryDto FromStory(Story story) => new(
        story.Title,
        story.Url,
        story.Author,
        story.Time,
        story.Score,
        story.CommentCount);
}
