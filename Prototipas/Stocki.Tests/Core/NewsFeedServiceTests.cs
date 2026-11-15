using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Stocki.Core.Exceptions;
using Stocki.Core.Models;
using Stocki.Core.News;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Core;

public sealed class NewsFeedServiceTests
{
    private static readonly DateTime Now = new(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeNewsSource _newsSource = new();
    private readonly FakeNewsAnalyzer _newsAnalyzer = new();
    private readonly InMemoryArticleRepository _articleRepository = new();
    private readonly InMemoryCompanyRepository _companyRepository = new();
    private readonly NewsFeedOptions _options = new();
    private readonly Company _apple = new() { Id = 1, Name = "Apple", Ticker = "AAPL", SearchQuery = "Apple" };

    private NewsFeedService CreateService() => new(
        _newsSource,
        _newsAnalyzer,
        _articleRepository,
        _companyRepository,
        new FakeTimeProvider(Now),
        Options.Create(_options),
        NullLogger<NewsFeedService>.Instance);

    private NewsItem CreateItem(string url, int hoursAgo = 1, int? textLength = null) => new(
        Title: $"Title {url}",
        Description: new string('d', textLength ?? _options.MinTextLength),
        Content: null,
        Url: url,
        SourceName: "Reuters",
        PublishedAt: Now.AddHours(-hoursAgo));

    [Fact]
    public async Task RefreshAsync_ValidArticle_SavesArticleWithAnalysis()
    {
        _newsSource.Items.Add(CreateItem("https://news.com/apple"));

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.Updated, result.Status);
        Assert.Equal(1, result.AddedCount);

        var saved = Assert.Single(_articleRepository.Articles);
        Assert.Equal("https://news.com/apple", saved.Url);
        Assert.Equal(_apple.Id, saved.CompanyId);
        Assert.Equal(FakeNewsAnalyzer.DefaultAnalysis.Summary, saved.Summary);
        Assert.Equal(FakeNewsAnalyzer.DefaultAnalysis.Sentiment, saved.Sentiment);
        Assert.Equal(FakeNewsAnalyzer.DefaultAnalysis.ImportanceScore, saved.ImportanceScore);
        Assert.Equal(Now, _apple.LastFetchedAt);
    }

    [Fact]
    public async Task RefreshAsync_OnlyShortArticle_SkipsAnalysisAndReportsNoNews()
    {
        _newsSource.Items.Add(CreateItem("https://news.com/short", textLength: _options.MinTextLength - 1));

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.NoNewArticles, result.Status);
        Assert.Empty(_newsAnalyzer.AnalyzedUrls);
        Assert.Empty(_articleRepository.Articles);
    }

    [Fact]
    public async Task RefreshAsync_ShortAndValidArticles_AnalyzesOnlyValidOne()
    {
        _newsSource.Items.Add(CreateItem("https://news.com/short", textLength: 10));
        _newsSource.Items.Add(CreateItem("https://news.com/valid"));

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.Updated, result.Status);
        Assert.Equal(["https://news.com/valid"], _newsAnalyzer.AnalyzedUrls);
    }

    [Fact]
    public async Task RefreshAsync_SourceUnavailable_ReturnsStatusWithoutThrowing()
    {
        _newsSource.ExceptionToThrow = new NewsSourceException(NewsSourceError.Unavailable, "Server is down");

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.SourceUnavailable, result.Status);
        Assert.Null(_apple.LastFetchedAt);
    }

    [Fact]
    public async Task RefreshAsync_SourceRateLimited_ReturnsRateLimitedStatus()
    {
        _newsSource.ExceptionToThrow = new NewsSourceException(NewsSourceError.RateLimited, "Too many requests");

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.SourceRateLimited, result.Status);
    }

    [Fact]
    public async Task RefreshAsync_ArticleWithAlreadySavedUrl_IsNotAnalyzedAgain()
    {
        _articleRepository.Articles.Add(new Article { CompanyId = _apple.Id, Url = "https://news.com/old", PublishedAt = Now.AddDays(-1) });
        _newsSource.Items.Add(CreateItem("https://news.com/old"));

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.NoNewArticles, result.Status);
        Assert.Empty(_newsAnalyzer.AnalyzedUrls);
        Assert.Single(_articleRepository.Articles);
    }

    [Fact]
    public async Task RefreshAsync_SameUrlTwiceInResponse_IsAnalyzedOnce()
    {
        _newsSource.Items.Add(CreateItem("https://news.com/apple"));
        _newsSource.Items.Add(CreateItem("https://news.com/apple"));

        await CreateService().RefreshAsync(_apple);

        Assert.Single(_newsAnalyzer.AnalyzedUrls);
    }

    [Fact]
    public async Task RefreshAsync_RefreshedWithinCooldown_DoesNotCallSource()
    {
        _apple.LastFetchedAt = Now - _options.RefreshCooldown / 2;

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.RecentlyRefreshed, result.Status);
        Assert.Equal(0, _newsSource.CallCount);
    }

    [Fact]
    public async Task RefreshAsync_CooldownExpired_CallsSource()
    {
        _apple.LastFetchedAt = Now - _options.RefreshCooldown;

        await CreateService().RefreshAsync(_apple);

        Assert.Equal(1, _newsSource.CallCount);
    }

    [Fact]
    public async Task RefreshAsync_AnalysisFails_ReturnsFailureAndAllowsImmediateRetry()
    {
        _newsAnalyzer.ShouldFail = true;
        _newsSource.Items.Add(CreateItem("https://news.com/apple"));

        var result = await CreateService().RefreshAsync(_apple);

        Assert.Equal(NewsRefreshStatus.AnalysisFailed, result.Status);
        Assert.Equal(1, result.FailedCount);
        Assert.Empty(_articleRepository.Articles);
        Assert.Null(_apple.LastFetchedAt);
        Assert.Equal(0, _companyRepository.UpdateCount);
    }

    [Fact]
    public async Task RefreshAsync_MoreArticlesThanLimit_AnalyzesOnlyNewest()
    {
        _options.MaxArticlesPerRefresh = 2;
        _newsSource.Items.Add(CreateItem("https://news.com/oldest", hoursAgo: 3));
        _newsSource.Items.Add(CreateItem("https://news.com/newest", hoursAgo: 1));
        _newsSource.Items.Add(CreateItem("https://news.com/middle", hoursAgo: 2));

        await CreateService().RefreshAsync(_apple);

        Assert.Equal(["https://news.com/newest", "https://news.com/middle"], _newsAnalyzer.AnalyzedUrls);
    }

    [Fact]
    public async Task RefreshAsync_HasSavedArticles_RequestsOnlyNewerNews()
    {
        var latestPublishedAt = Now.AddHours(-5);
        _articleRepository.Articles.Add(new Article { CompanyId = _apple.Id, Url = "https://news.com/a", PublishedAt = latestPublishedAt });
        _articleRepository.Articles.Add(new Article { CompanyId = _apple.Id, Url = "https://news.com/b", PublishedAt = Now.AddDays(-2) });

        await CreateService().RefreshAsync(_apple);

        Assert.Equal(latestPublishedAt, _newsSource.LastPublishedAfter);
    }
}
