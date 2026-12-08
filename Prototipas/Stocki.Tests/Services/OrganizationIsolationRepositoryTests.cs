using Microsoft.EntityFrameworkCore;
using Stocki.Core.Models;
using Stocki.Services.Data;
using Stocki.Services.Data.Repositories;

namespace Stocki.Tests.Services;

/// <summary>
/// Klientų (organizacijų) duomenų izoliacija saugyklos lygiu su tikra SQLite DB.
/// A = „Investavimo klubas VU“, B = „Kauno investuotojai“. Abi seka Apple.
/// </summary>
public sealed class OrganizationIsolationRepositoryTests : IDisposable
{
    private const int OrganizationA = SeedData.VuOrganizationId;
    private const int OrganizationB = SeedData.KaunasOrganizationId;
    private const int AppleId = 1;
    private const int TeslaId = 4; // seka tik B

    private readonly SqliteTestDatabase _database = new();
    private readonly ArticleRepository _articleRepository;
    private readonly CompanyRepository _companyRepository;
    private readonly OrganizationRepository _organizationRepository;
    private readonly Article _articleOfA;
    private readonly Article _articleOfB;

    public OrganizationIsolationRepositoryTests()
    {
        _articleRepository = new ArticleRepository(_database.DbContext);
        _companyRepository = new CompanyRepository(_database.DbContext);
        _organizationRepository = new OrganizationRepository(_database.DbContext);

        _articleOfA = CreateArticle(OrganizationA, "https://news.com/a", importance: 5);
        _articleOfB = CreateArticle(OrganizationB, "https://news.com/b", importance: 5);
        _database.DbContext.Articles.AddRange(_articleOfA, _articleOfB);
        _database.DbContext.SaveChanges();
        _database.DbContext.ChangeTracker.Clear();
    }

    [Fact]
    public async Task GetByCompanyAsync_SameCompany_ReturnsOnlyOwnOrganizationArticles()
    {
        var articles = await _articleRepository.GetByCompanyAsync(OrganizationA, AppleId, minImportanceScore: 1);

        Assert.Equal([_articleOfA.Id], articles.Select(article => article.Id));
    }

    [Fact]
    public async Task GetByIdAsync_OtherOrganizationArticleId_ReturnsNull()
    {
        var article = await _articleRepository.GetByIdAsync(OrganizationA, _articleOfB.Id);

        Assert.Null(article);
    }

    [Fact]
    public async Task GetByIdAsync_OwnArticleId_ReturnsArticle()
    {
        var article = await _articleRepository.GetByIdAsync(OrganizationB, _articleOfB.Id);

        Assert.NotNull(article);
        Assert.Equal("https://news.com/b", article.Url);
    }

    [Fact]
    public async Task DeleteAsync_OtherOrganizationArticleId_ReturnsFalseAndKeepsArticle()
    {
        var deleted = await _articleRepository.DeleteAsync(OrganizationA, _articleOfB.Id);

        Assert.False(deleted);
        Assert.True(await _database.DbContext.Articles.AnyAsync(article => article.Id == _articleOfB.Id));
    }

    [Fact]
    public async Task DeleteAsync_OwnArticle_DeletesIt()
    {
        var deleted = await _articleRepository.DeleteAsync(OrganizationA, _articleOfA.Id);

        Assert.True(deleted);
        Assert.False(await _database.DbContext.Articles.AnyAsync(article => article.Id == _articleOfA.Id));
    }

    [Fact]
    public async Task GetFeedAsync_ReturnsOnlyOwnOrganizationArticles()
    {
        var feed = await _articleRepository.GetFeedAsync(OrganizationA, minImportanceScore: 1, maxCount: 50);

        Assert.Equal([_articleOfA.Id], feed.Select(article => article.Id));
        Assert.Equal("Apple", feed[0].Company.Name);
    }

    [Fact]
    public async Task GetExistingUrlsAsync_UrlSavedByOtherOrganization_IsNotReported()
    {
        var existing = await _articleRepository.GetExistingUrlsAsync(OrganizationA, AppleId, ["https://news.com/b"]);

        Assert.Empty(existing);
    }

    [Fact]
    public async Task UnfollowAsync_CompanyFollowedByOtherOrganization_DoesNotChangeOtherOrganization()
    {
        // A bando "nebesekti" B sekamų įmonių (net žinodama jų ID)
        await _companyRepository.UnfollowAsync(OrganizationA, TeslaId);
        await _companyRepository.UnfollowAsync(OrganizationA, AppleId);

        var followedByB = await _companyRepository.GetFollowedIdsAsync(OrganizationB);
        Assert.Contains(TeslaId, followedByB);
        Assert.Contains(AppleId, followedByB);
        Assert.DoesNotContain(AppleId, await _companyRepository.GetFollowedIdsAsync(OrganizationA));
    }

    [Fact]
    public async Task GetFollowedAsync_CompanyFollowedOnlyByOtherOrganization_ReturnsNull()
    {
        Assert.Null(await _companyRepository.GetFollowedAsync(OrganizationA, TeslaId));
        Assert.NotNull(await _companyRepository.GetFollowedAsync(OrganizationB, TeslaId));
    }

    [Fact]
    public async Task UpdateFollowedAsync_ChangesFetchTimeOnlyForOwnOrganization()
    {
        var followedByA = await _companyRepository.GetFollowedAsync(OrganizationA, AppleId);
        followedByA!.LastFetchedAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        await _companyRepository.UpdateFollowedAsync(followedByA);

        Assert.Equal(followedByA.LastFetchedAt, (await _companyRepository.GetFollowedAsync(OrganizationA, AppleId))!.LastFetchedAt);
        Assert.Null((await _companyRepository.GetFollowedAsync(OrganizationB, AppleId))!.LastFetchedAt);
    }

    [Fact]
    public async Task UpdateMinImportanceScoreAsync_ChangesOnlyOwnOrganization()
    {
        await _organizationRepository.UpdateMinImportanceScoreAsync(OrganizationA, 7);

        Assert.Equal(7, (await _organizationRepository.GetByIdAsync(OrganizationA))!.MinImportanceScore);
        Assert.Equal(1, (await _organizationRepository.GetByIdAsync(OrganizationB))!.MinImportanceScore);
    }

    private static Article CreateArticle(int organizationId, string url, int importance) => new()
    {
        OrganizationId = organizationId,
        CompanyId = AppleId,
        Title = "Apple news",
        Url = url,
        PublishedAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc),
        Summary = "Santrauka.",
        Sentiment = Sentiment.Neutral,
        ImportanceScore = importance,
        AnalyzedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc)
    };

    public void Dispose() => _database.Dispose();
}
