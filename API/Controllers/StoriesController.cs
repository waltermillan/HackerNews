using System.ComponentModel.DataAnnotations;
using HackerNews.API.Dtos;
using HackerNews.Core;
using HackerNews.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HackerNews.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class StoriesController(IStoryService storyService) : ControllerBase
{
    /// <summary>
    /// Returns the best <paramref name="n"/> Hacker News stories in descending order of score.
    /// </summary>
    /// <param name="n">Number of stories to return (1-200).</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects.</param>
    [HttpGet("best/{n:int}")]
    [ProducesResponseType<IReadOnlyList<StoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<StoryDto>>> GetBestStories(
        [Range(1, StoryLimits.MaxCount)] int n,
        CancellationToken cancellationToken)
    {
        var stories = await storyService.GetBestStoriesAsync(n, cancellationToken);

        return Ok(stories.Select(StoryDto.FromStory).ToArray());
    }
}
