using HackerNews.Infrastructure.Clients;
using HackerNews.Tests.Fakes;

namespace HackerNews.Tests.UnitTests;

public class HackerNewsClientTests
{
    private static HackerNewsClient CreateClient(Dictionary<string, string> responses) =>
        new(new HttpClient(new StubHttpMessageHandler(responses)) { BaseAddress = new Uri("http://hn.test/v0/") });

    [Fact]
    public async Task GetBestStoryIdsAsync_ReturnsIdsFromBestStoriesEndpoint()
    {
        var client = CreateClient(new() { ["v0/beststories.json"] = "[3,1,2]" });

        var ids = await client.GetBestStoryIdsAsync(CancellationToken.None);

        Assert.Equal(new[] { 3, 1, 2 }, ids);
    }

    [Fact]
    public async Task GetStoryAsync_MapsAllFieldsOfTheItem()
    {
        var client = CreateClient(new()
        {
            ["v0/item/21233041.json"] = """
                {"by":"ismaildonmez","descendants":572,"id":21233041,"score":1716,"time":1570887781,
                 "title":"A uBlock Origin update was rejected from the Chrome Web Store","type":"story",
                 "url":"https://github.com/uBlockOrigin/uBlock-issues/issues/745","kids":[1,2]}
                """
        });

        var story = await client.GetStoryAsync(21233041, CancellationToken.None);

        Assert.NotNull(story);
        Assert.Equal(21233041, story.Id);
        Assert.Equal("A uBlock Origin update was rejected from the Chrome Web Store", story.Title);
        Assert.Equal("https://github.com/uBlockOrigin/uBlock-issues/issues/745", story.Url);
        Assert.Equal("ismaildonmez", story.Author);
        Assert.Equal(new DateTimeOffset(2019, 10, 12, 13, 43, 1, TimeSpan.Zero), story.Time);
        Assert.Equal(1716, story.Score);
        Assert.Equal(572, story.CommentCount);
    }

    [Fact]
    public async Task GetStoryAsync_AskHnStoryWithoutUrlOrComments_HasNullUrlAndZeroComments()
    {
        var client = CreateClient(new()
        {
            ["v0/item/1.json"] = """{"by":"pg","id":1,"score":10,"time":0,"title":"Ask HN: anything","type":"story"}"""
        });

        var story = await client.GetStoryAsync(1, CancellationToken.None);

        Assert.NotNull(story);
        Assert.Null(story.Url);
        Assert.Equal(0, story.CommentCount);
    }

    [Theory]
    [InlineData("""{"id":1,"type":"comment","score":5}""")]
    [InlineData("""{"id":1,"type":"story","deleted":true}""")]
    [InlineData("""{"id":1,"type":"story","dead":true,"score":5}""")]
    [InlineData("null")]
    public async Task GetStoryAsync_ReturnsNull_ForItemsThatAreNotValidStories(string json)
    {
        var client = CreateClient(new() { ["v0/item/1.json"] = json });

        var story = await client.GetStoryAsync(1, CancellationToken.None);

        Assert.Null(story);
    }
}
