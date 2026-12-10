using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.News;

public sealed class NewsFeedService(
    INewsSource newsSource,
    INewsAnalyzer newsAnalyzer,
    IArticleRepository articleRepository,
    ICompanyRepository companyRepository,
    TimeProvider timeProvider,
    IOptions<NewsFeedOptions> options,
    ILogger<NewsFeedService> logger)
{
    private readonly NewsFeedOptions _options = options.Value;

    public async Task<NewsRefreshResult> RefreshAsync(
        OrganizationCompany followedCompany,
        CancellationToken cancellationToken = default)
    {
        var organizationId = followedCompany.OrganizationId;
        var company = followedCompany.Company;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (WasRecentlyRefreshed(followedCompany, now))
        {
            return new NewsRefreshResult(NewsRefreshStatus.RecentlyRefreshed);
        }

        var publishedAfter = await articleRepository.GetLatestPublishedAtAsync(
            organizationId, company.Id, cancellationToken);

        IReadOnlyList<NewsItem> items;
        try
        {
            items = await newsSource.GetLatestAsync(company.SearchQuery, publishedAfter, cancellationToken);
        }
        catch (NewsSourceException ex)
        {
            logger.LogWarning(ex, "Could not fetch news for {Company}", company.Name);
            return new NewsRefreshResult(ex.Error == NewsSourceError.RateLimited
                ? NewsRefreshStatus.SourceRateLimited
                : NewsRefreshStatus.SourceUnavailable);
        }

        var candidates = await SelectCandidatesAsync(organizationId, company.Id, items, cancellationToken);
        var (newArticles, failedCount) = await AnalyzeAsync(
            organizationId, company, candidates, now, cancellationToken);

        if (newArticles.Count > 0)
        {
            await articleRepository.AddRangeAsync(newArticles, cancellationToken);
        }

        if (failedCount == 0)
        {
            followedCompany.LastFetchedAt = now;
            await companyRepository.UpdateFollowedAsync(followedCompany, cancellationToken);
        }

        return new NewsRefreshResult(
            DetermineStatus(candidates.Count, newArticles.Count),
            newArticles.Count,
            failedCount);
    }

    private bool WasRecentlyRefreshed(OrganizationCompany followedCompany, DateTime now) =>
        followedCompany.LastFetchedAt is { } lastFetchedAt
        && now - lastFetchedAt < _options.RefreshCooldown;

    private async Task<IReadOnlyList<NewsItem>> SelectCandidatesAsync(
        int organizationId,
        int companyId,
        IReadOnlyList<NewsItem> items,
        CancellationToken cancellationToken)
    {
        var longEnough = items
            .Where(item => item.TextLength >= _options.MinTextLength)
            .DistinctBy(item => item.Url)
            .ToList();

        var existingUrls = await articleRepository.GetExistingUrlsAsync(
            organizationId, companyId, longEnough.Select(item => item.Url), cancellationToken);

        return longEnough
            .Where(item => !existingUrls.Contains(item.Url))
            .OrderByDescending(item => item.PublishedAt)
            .Take(_options.MaxArticlesPerRefresh)
            .ToList();
    }

    private async Task<(List<Article> Articles, int FailedCount)> AnalyzeAsync(
        int organizationId,
        Company company,
        IReadOnlyList<NewsItem> candidates,
        DateTime analyzedAt,
        CancellationToken cancellationToken)
    {
        var articles = new List<Article>();
        var failedCount = 0;

        foreach (var item in candidates)
        {
            var analysis = await newsAnalyzer.AnalyzeAsync(item, company.Name, cancellationToken);

            if (analysis is null)
            {
                failedCount++;
                continue;
            }

            articles.Add(CreateArticle(organizationId, company.Id, item, analysis, analyzedAt));
        }

        return (articles, failedCount);
    }

    private static NewsRefreshStatus DetermineStatus(int candidateCount, int addedCount) =>
        (candidateCount, addedCount) switch
        {
            (0, _) => NewsRefreshStatus.NoNewArticles,
            (_, 0) => NewsRefreshStatus.AnalysisFailed,
            _ => NewsRefreshStatus.Updated
        };

    private static Article CreateArticle(
        int organizationId,
        int companyId,
        NewsItem item,
        NewsAnalysis analysis,
        DateTime analyzedAt) =>
        new()
        {
            OrganizationId = organizationId,
            CompanyId = companyId,
            Title = item.Title,
            Description = item.Description,
            Url = item.Url,
            SourceName = item.SourceName,
            PublishedAt = item.PublishedAt,
            Summary = analysis.Summary,
            Sentiment = analysis.Sentiment,
            ImportanceScore = analysis.ImportanceScore,
            AnalyzedAt = analyzedAt
        };
}
