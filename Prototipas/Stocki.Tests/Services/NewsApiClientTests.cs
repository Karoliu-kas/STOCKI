using System.Net;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Services.NewsApi;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Services;

public sealed class NewsApiClientTests
{
    private const string BaseUrl = "https://newsapi.test/v2/";

    private static NewsApiClient CreateClient(FakeHttpMessageHandler handler) =>
        new(handler.CreateClient(BaseUrl), Options.Create(new NewsApiOptions { ApiKey = "test-key" }));

    [Fact]
    public async Task GetLatestAsync_ValidResponse_ReturnsCleanedNewsItems()
    {
        const string body = """
            {
              "status": "ok",
              "totalResults": 1,
              "articles": [{
                "source": { "id": null, "name": "Reuters" },
                "title": "Apple &amp; investors",
                "description": "Apple <b>shares</b> rose.",
                "url": "https://news.com/apple?a=1&amp;b=2",
                "publishedAt": "2026-11-11T12:59:27Z",
                "content": "<ul><li>Apple reported</li></ul>\r\nrecord revenue… [+6185 chars]"
              }]
            }
            """;
        var handler = FakeHttpMessageHandler.RespondingWith(HttpStatusCode.OK, body);

        var items = await CreateClient(handler).GetLatestAsync("Apple", publishedAfter: null);

        var item = Assert.Single(items);
        Assert.Equal("Apple & investors", item.Title);
        Assert.Equal("Apple shares rose.", item.Description);
        Assert.Equal("Apple reported record revenue…", item.Content);
        Assert.Equal("https://news.com/apple?a=1&b=2", item.Url);
        Assert.Equal("Reuters", item.SourceName);
        Assert.Equal(new DateTime(2026, 11, 11, 12, 59, 27, DateTimeKind.Utc), item.PublishedAt);
    }

    [Fact]
    public async Task GetLatestAsync_RemovedOrIncompleteArticles_AreSkipped()
    {
        const string body = """
            {
              "status": "ok",
              "articles": [
                { "title": "[Removed]", "url": "https://removed.com", "publishedAt": "2026-11-11T12:00:00Z" },
                { "title": null, "url": "https://no-title.com", "publishedAt": "2026-11-11T12:00:00Z" },
                { "title": "No url", "url": null, "publishedAt": "2026-11-11T12:00:00Z" },
                { "title": "Valid", "url": "https://valid.com", "publishedAt": "2026-11-11T12:00:00Z" }
              ]
            }
            """;
        var handler = FakeHttpMessageHandler.RespondingWith(HttpStatusCode.OK, body);

        var items = await CreateClient(handler).GetLatestAsync("Apple", publishedAfter: null);

        Assert.Equal("https://valid.com", Assert.Single(items).Url);
    }

    [Fact]
    public async Task GetLatestAsync_WithPublishedAfter_SendsQueryAndFromParameters()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(HttpStatusCode.OK, """{"status": "ok", "articles": []}""");
        var publishedAfter = new DateTime(2026, 11, 10, 8, 30, 0, DateTimeKind.Utc);

        await CreateClient(handler).GetLatestAsync("Apple AND stock", publishedAfter);

        var query = handler.LastRequest!.RequestUri!.Query;
        Assert.Contains("q=Apple%20AND%20stock", query);
        Assert.Contains("from=2026-11-10T08:30:00", query);
    }

    [Fact]
    public async Task GetLatestAsync_TooManyRequests_ThrowsRateLimited()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(HttpStatusCode.TooManyRequests);

        var exception = await Assert.ThrowsAsync<NewsSourceException>(
            () => CreateClient(handler).GetLatestAsync("Apple", publishedAfter: null));

        Assert.Equal(NewsSourceError.RateLimited, exception.Error);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.Unauthorized, """{"status": "error", "code": "apiKeyInvalid"}""")]
    [InlineData(HttpStatusCode.OK, """{"status": "error", "message": "Something went wrong"}""")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task GetLatestAsync_ErrorResponse_ThrowsUnavailable(HttpStatusCode statusCode, string body)
    {
        var handler = FakeHttpMessageHandler.RespondingWith(statusCode, body);

        var exception = await Assert.ThrowsAsync<NewsSourceException>(
            () => CreateClient(handler).GetLatestAsync("Apple", publishedAfter: null));

        Assert.Equal(NewsSourceError.Unavailable, exception.Error);
    }

    [Fact]
    public async Task GetLatestAsync_ServerUnreachable_ThrowsUnavailable()
    {
        var handler = FakeHttpMessageHandler.Throwing(new HttpRequestException("Connection refused"));

        var exception = await Assert.ThrowsAsync<NewsSourceException>(
            () => CreateClient(handler).GetLatestAsync("Apple", publishedAfter: null));

        Assert.Equal(NewsSourceError.Unavailable, exception.Error);
    }
}
