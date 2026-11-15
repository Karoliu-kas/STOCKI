using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.SampleData;

/// <summary>
/// Atsarginis naujienų šaltinis: grąžina pavyzdines naujienas vietoj NewsAPI.
/// Įjungiamas nustatymu NewsApi:UseSampleData.
/// </summary>
internal sealed class SampleNewsSource(TimeProvider timeProvider) : INewsSource
{
    private const string SourceName = "Stocki pavyzdiniai duomenys";
    private const string BaseUrl = "https://example.com/stocki-sample/";

    public Task<IReadOnlyList<NewsItem>> GetLatestAsync(
        string query,
        DateTime? publishedAfter,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        IReadOnlyList<NewsItem> items = SampleArticles.All
            .Where(article => query.Contains(article.Keyword, StringComparison.OrdinalIgnoreCase))
            .Select(article => ToNewsItem(article, now))
            .Where(item => publishedAfter is null || item.PublishedAt > publishedAfter)
            .ToList();

        return Task.FromResult(items);
    }

    private static NewsItem ToNewsItem(SampleArticle article, DateTime now) => new(
        Title: article.Title,
        Description: article.Description,
        Content: article.Content,
        Url: BaseUrl + article.Slug,
        SourceName: SourceName,
        PublishedAt: now.AddHours(-article.HoursAgo));
}
