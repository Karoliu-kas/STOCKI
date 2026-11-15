using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.News;

/// <summary>
/// Pagrindinis modulis: gauna naujas įmonės naujienas, jas atrenka, perduoda AI analizei ir išsaugo.
/// </summary>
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

    public async Task<NewsRefreshResult> RefreshAsync(Company company, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (WasRecentlyRefreshed(company, now))
        {
            return new NewsRefreshResult(NewsRefreshStatus.RecentlyRefreshed);
        }

        // Prašoma tik naujienų, naujesnių už jau turimas. Dublikatai ties riba atmetami pagal URL.
        var publishedAfter = await articleRepository.GetLatestPublishedAtAsync(company.Id, cancellationToken);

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

        var candidates = await SelectCandidatesAsync(company.Id, items, cancellationToken);
        var (newArticles, failedCount) = await AnalyzeAsync(company, candidates, now, cancellationToken);

        if (newArticles.Count > 0)
        {
            await articleRepository.AddRangeAsync(newArticles, cancellationToken);
        }

        // Jei kažko nepavyko apdoroti, laikas neatnaujinamas, kad vartotojas galėtų iš karto bandyti dar kartą
        if (failedCount == 0)
        {
            company.LastFetchedAt = now;
            await companyRepository.UpdateAsync(company, cancellationToken);
        }

        return new NewsRefreshResult(
            DetermineStatus(candidates.Count, newArticles.Count),
            newArticles.Count,
            failedCount);
    }

    private bool WasRecentlyRefreshed(Company company, DateTime now) =>
        company.LastFetchedAt is { } lastFetchedAt
        && now - lastFetchedAt < _options.RefreshCooldown;

    private async Task<IReadOnlyList<NewsItem>> SelectCandidatesAsync(
        int companyId,
        IReadOnlyList<NewsItem> items,
        CancellationToken cancellationToken)
    {
        var longEnough = items
            .Where(item => item.TextLength >= _options.MinTextLength)
            .DistinctBy(item => item.Url)
            .ToList();

        var existingUrls = await articleRepository.GetExistingUrlsAsync(
            companyId, longEnough.Select(item => item.Url), cancellationToken);

        return longEnough
            .Where(item => !existingUrls.Contains(item.Url))
            .OrderByDescending(item => item.PublishedAt)
            .Take(_options.MaxArticlesPerRefresh)
            .ToList();
    }

    private async Task<(List<Article> Articles, int FailedCount)> AnalyzeAsync(
        Company company,
        IReadOnlyList<NewsItem> candidates,
        DateTime analyzedAt,
        CancellationToken cancellationToken)
    {
        var articles = new List<Article>();
        var failedCount = 0;

        // Analizuojama po vieną, kad nebūtų viršytas AI serviso užklausų limitas
        foreach (var item in candidates)
        {
            var analysis = await newsAnalyzer.AnalyzeAsync(item, company.Name, cancellationToken);

            if (analysis is null)
            {
                failedCount++;
                continue;
            }

            articles.Add(CreateArticle(company.Id, item, analysis, analyzedAt));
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

    private static Article CreateArticle(int companyId, NewsItem item, NewsAnalysis analysis, DateTime analyzedAt) =>
        new()
        {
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
