using System.Net;
using System.Text.Json;
using HackerNews.Tests.Fakes;

namespace HackerNews.Tests.IntegrationTests;

public class StoriesEndpointTests
{
    private static FakeHackerNewsClient ClientWithStories() => new FakeHackerNewsClient()
        .WithStory(1, score: 100)
        .WithStory(2, score: 300)
        .WithStory(3, score: 200, url: null)
        .WithStory(4, score: 50);

    [Fact]
    public async Task GetBest_ReturnsTheBestNStoriesSortedByScore_WithTheRequiredContract()
    {
        await using var factory = new HackerNewsApiFactory(ClientWithStories());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/stories/best/3");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = json.RootElement.EnumerateArray().ToArray();

        Assert.Equal(new[] { 300, 200, 100 }, items.Select(i => i.GetProperty("score").GetInt32()));

        var first = items[0];
        Assert.Equal(
            new[] { "title", "uri", "postedBy", "time", "score", "commentCount" },
            first.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Story 2", first.GetProperty("title").GetString());
        Assert.Equal("https://example.com", first.GetProperty("uri").GetString());
        Assert.Equal("user2", first.GetProperty("postedBy").GetString());
        Assert.Equal("2019-10-12T13:43:01+00:00", first.GetProperty("time").GetString());
        Assert.Equal(4, first.GetProperty("commentCount").GetInt32());

        Assert.Equal(JsonValueKind.Null, items[1].GetProperty("uri").ValueKind);
    }

    [Fact]
    public async Task GetBest_ManyConcurrentRequests_DoNotCallHackerNewsAgain()
    {
        await using var factory = new HackerNewsApiFactory(ClientWithStories());
        using var client = factory.CreateClient();
        await client.GetAsync("/api/stories/best/1"); // wait for the first snapshot
        var callsAfterWarmUp = factory.FakeClient.ItemCalls;

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 200).Select(_ => client.GetAsync("/api/stories/best/4")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(callsAfterWarmUp, factory.FakeClient.ItemCalls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(201)]
    public async Task GetBest_Returns400_ForAnOutOfRangeN(int n)
    {
        await using var factory = new HackerNewsApiFactory(ClientWithStories());
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/stories/best/{n}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetBest_Returns404_WhenNIsNotANumber()
    {
        await using var factory = new HackerNewsApiFactory(ClientWithStories());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/stories/best/abc");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetBest_Returns503WithRetryAfter_WhenHackerNewsIsUnreachableAtStartUp()
    {
        var fake = new FakeHackerNewsClient { FailIds = true };
        await using var factory = new HackerNewsApiFactory(fake, initialLoadTimeout: TimeSpan.FromMilliseconds(200));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/stories/best/10");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(response.Headers.Contains("Retry-After"));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_IsHealthy_OnceTheStoriesAreLoaded()
    {
        await using var factory = new HackerNewsApiFactory(ClientWithStories());
        using var client = factory.CreateClient();
        await client.GetAsync("/api/stories/best/1");

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
