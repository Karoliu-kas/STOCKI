using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record ArticleResponse(
    int Id,
    string Title,
    string Url,
    string? SourceName,
    DateTime PublishedAt,
    string Summary,
    Sentiment Sentiment,
    int ImportanceScore)
{
    public static ArticleResponse From(Article article) =>
        new(
            article.Id,
            article.Title,
            article.Url,
            article.SourceName,
            article.PublishedAt,
            article.Summary,
            article.Sentiment,
            article.ImportanceScore);
}
