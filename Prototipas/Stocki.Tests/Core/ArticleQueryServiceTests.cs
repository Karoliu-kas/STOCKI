using Stocki.Core.Models;
using Stocki.Core.News;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Core;

public sealed class ArticleQueryServiceTests
{
    private const int OrganizationA = 1;
    private const int OrganizationB = 2;
    private const int AppleId = 1;

    private readonly InMemoryArticleRepository _articleRepository = new();
    private readonly InMemoryOrganizationRepository _organizationRepository = new();
    private readonly ArticleQueryService _service;

    public ArticleQueryServiceTests()
    {
        _service = new ArticleQueryService(_articleRepository, _organizationRepository);

        _organizationRepository.Organizations.Add(new Organization { Id = OrganizationA, MinImportanceScore = 1 });
        _organizationRepository.Organizations.Add(new Organization { Id = OrganizationB, MinImportanceScore = 1 });

        // Abiem organizacijoms – tie patys duomenys: naujienos su svarba 2, 5 ir 8
        var nextId = 1;
        foreach (var organizationId in new[] { OrganizationA, OrganizationB })
        {
            foreach (var importance in new[] { 2, 5, 8 })
            {
                _articleRepository.Articles.Add(new Article
                {
                    Id = nextId++,
                    OrganizationId = organizationId,
                    CompanyId = AppleId,
                    Url = $"https://news.com/{organizationId}/{importance}",
                    ImportanceScore = importance,
                    PublishedAt = DateTime.UtcNow.AddHours(-importance)
                });
            }
        }
    }

    [Fact]
    public async Task GetCompanyArticlesAsync_DefaultThreshold_ReturnsAllArticles()
    {
        var articles = await _service.GetCompanyArticlesAsync(OrganizationA, AppleId);

        Assert.Equal(3, articles.Count);
    }

    [Fact]
    public async Task GetCompanyArticlesAsync_ThresholdChangedForA_OnlyAGetsFewerArticles()
    {
        await _organizationRepository.UpdateMinImportanceScoreAsync(OrganizationA, 5);

        var articlesOfA = await _service.GetCompanyArticlesAsync(OrganizationA, AppleId);
        var articlesOfB = await _service.GetCompanyArticlesAsync(OrganizationB, AppleId);

        Assert.Equal([5, 8], articlesOfA.Select(article => article.ImportanceScore).Order());
        Assert.Equal(3, articlesOfB.Count);
    }

    [Fact]
    public async Task GetFeedAsync_ThresholdEqualToScore_IncludesArticle()
    {
        // Ribinis atvejis: svarba lygi slenksčiui – naujiena rodoma (>=)
        await _organizationRepository.UpdateMinImportanceScoreAsync(OrganizationA, 8);

        var feed = await _service.GetFeedAsync(OrganizationA);

        Assert.Equal(8, Assert.Single(feed).ImportanceScore);
    }
}
