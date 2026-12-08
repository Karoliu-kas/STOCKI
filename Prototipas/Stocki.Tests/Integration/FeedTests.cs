using System.Net.Http.Json;
using Stocki.Api.Contracts;
using Stocki.Services.Data;

namespace Stocki.Tests.Integration;

public sealed class FeedTests : IDisposable
{
    private const int AppleId = 1;
    private const int MicrosoftId = 2; // seka tik A (VU)
    private const int TeslaId = 4;     // seka tik B (Kaunas)

    private readonly StockiApiFactory _factory = new();

    [Fact]
    public async Task GetFeed_ReturnsOwnFollowedCompaniesNewestFirstWithCompanyName()
    {
        // AddArticleAsync: kuo mažesnė svarba, tuo naujesnė naujiena
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/apple", importance: 4);
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, MicrosoftId, "https://news.com/msft", importance: 2);
        await _factory.AddArticleAsync(SeedData.KaunasOrganizationId, AppleId, "https://news.com/b-apple", importance: 3);
        var viewerA = await _factory.LoginAsync(SeedData.VuViewer);

        var feed = await viewerA.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);

        Assert.Equal(["https://news.com/msft", "https://news.com/apple"], feed!.Select(article => article.Url));
        Assert.Equal(["Microsoft", "Apple"], feed.Select(article => article.CompanyName));
    }

    [Fact]
    public async Task GetFeed_ArticlesOfNotFollowedCompany_AreNotIncluded()
    {
        // A organizacija turi seną Tesla naujieną, bet Tesla nebeseka
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, TeslaId, "https://news.com/tesla");
        var viewerA = await _factory.LoginAsync(SeedData.VuViewer);

        var feed = await viewerA.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);

        Assert.Empty(feed!);
    }

    [Fact]
    public async Task GetFeed_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged()
    {
        foreach (var importance in new[] { 2, 5, 8 })
        {
            await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, $"https://news.com/a/{importance}", importance);
            await _factory.AddArticleAsync(SeedData.KaunasOrganizationId, AppleId, $"https://news.com/b/{importance}", importance);
        }

        var adminA = await _factory.LoginAsync(SeedData.VuAdmin);
        var viewerB = await _factory.LoginAsync(SeedData.KaunasViewer);

        (await adminA.PutAsJsonAsync("/api/organization/settings", new { minImportanceScore = 5 })).EnsureSuccessStatusCode();

        var feedA = await adminA.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);
        var feedB = await viewerB.GetFromJsonAsync<List<ArticleResponse>>("/api/feed", JsonOptions.Default);

        Assert.Equal([5, 8], feedA!.Select(article => article.ImportanceScore).Order());
        Assert.Equal(3, feedB!.Count);
    }

    public void Dispose() => _factory.Dispose();
}
