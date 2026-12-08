using System.Net;
using System.Net.Http.Json;
using Stocki.Api.Contracts;
using Stocki.Core.Exceptions;
using Stocki.Core.Models;
using Stocki.Core.News;
using Stocki.Services.Data;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Integration;

/// <summary>
/// Visas kelias per HTTP API, kai išoriniai servisai (pakeisti fake'ais) veikia arba neveikia.
/// </summary>
public sealed class ApiFaultToleranceTests : IDisposable
{
    private const int AppleId = 1;
    private const string RefreshPath = "/api/companies/1/articles/refresh";

    private readonly StockiApiFactory _factory = new();

    [Fact]
    public async Task Refresh_ValidNewsAndAnalysis_SavesArticleAndShowsItInFeed()
    {
        _factory.NewsSource.Items.Add(CreateNewsItem("https://news.com/apple-new"));
        var admin = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await admin.PostAsync(RefreshPath, null);
        var result = await response.Content.ReadFromJsonAsync<NewsRefreshResponse>(JsonOptions.Default);
        var feed = await admin.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(NewsRefreshStatus.Updated, result!.Status);
        Assert.Equal("Gauta naujų naujienų: 1.", result.Message);
        var article = Assert.Single(result.Articles);
        Assert.Equal("Apple pristatė naują produktą.", article.Summary);
        Assert.Equal(Sentiment.Positive, article.Sentiment);
        Assert.Equal(8, article.ImportanceScore);
        Assert.Equal("https://news.com/apple-new", Assert.Single(feed!).Url);
    }

    [Fact]
    public async Task Refresh_NewsApiUnavailable_ReturnsMessageAndSavedArticles()
    {
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/saved");
        _factory.NewsSource.ExceptionToThrow = new NewsSourceException(NewsSourceError.Unavailable, "Connection refused");
        var admin = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await admin.PostAsync(RefreshPath, null);
        var result = await response.Content.ReadFromJsonAsync<NewsRefreshResponse>(JsonOptions.Default);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(NewsRefreshStatus.SourceUnavailable, result!.Status);
        Assert.Equal("Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.", result.Message);
        Assert.Equal("https://news.com/saved", Assert.Single(result.Articles).Url);
    }

    [Fact]
    public async Task ReadEndpoints_NewsApiUnavailable_StillReturnSavedArticles()
    {
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/saved");
        _factory.NewsSource.ExceptionToThrow = new NewsSourceException(NewsSourceError.Unavailable, "Connection refused");
        var viewer = await _factory.LoginAsync(SeedData.VuViewer);

        var feed = await viewer.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);
        var companyArticles = await viewer.GetFromJsonAsync<List<ArticleResponse>>(
            $"/api/companies/{AppleId}/articles", JsonOptions.Default);

        Assert.Single(feed!);
        Assert.Single(companyArticles!);
    }

    [Fact]
    public async Task Refresh_AiReturnsInvalidJsonThreeTimes_ReturnsAnalysisFailedMessage()
    {
        var languageModel = new FakeLanguageModelClient(FakeLanguageModelClient.Returns("""{"summary": "Trūksta laukų"}"""));
        _factory.LanguageModel = languageModel;
        _factory.NewsSource.Items.Add(CreateNewsItem("https://news.com/apple-new"));
        var admin = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await admin.PostAsync(RefreshPath, null);
        var result = await response.Content.ReadFromJsonAsync<NewsRefreshResponse>(JsonOptions.Default);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(NewsRefreshStatus.AnalysisFailed, result!.Status);
        Assert.Equal("Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.", result.Message);
        Assert.Equal(3, languageModel.CallCount);
        Assert.Empty(result.Articles);
    }

    [Fact]
    public async Task Refresh_AiUnreachable_ReturnsAnalysisFailedMessageWithoutServerError()
    {
        _factory.LanguageModel = new FakeLanguageModelClient(
            FakeLanguageModelClient.Throws(new LanguageModelException("Gemini is unreachable")));
        _factory.NewsSource.Items.Add(CreateNewsItem("https://news.com/apple-new"));
        var admin = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await admin.PostAsync(RefreshPath, null);
        var result = await response.Content.ReadFromJsonAsync<NewsRefreshResponse>(JsonOptions.Default);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.", result!.Message);
    }

    private static NewsItem CreateNewsItem(string url) => new(
        Title: "Apple launches new product",
        Description: "Apple announced a new product line that analysts expect to support revenue growth next year.",
        Content: "The company said the product will be available in stores next month across major markets.",
        Url: url,
        SourceName: "Reuters",
        PublishedAt: DateTime.UtcNow.AddHours(-1));

    public void Dispose() => _factory.Dispose();
}
