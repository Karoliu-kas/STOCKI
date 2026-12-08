using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record ArticleResponse(
    int Id,
    int CompanyId,
    string? CompanyName,
    string Title,
    string Url,
    string? SourceName,
    DateTime PublishedAt,
    string Summary,
    Sentiment Sentiment,
    int ImportanceScore)
{
    // CompanyName užpildomas, kai saugykla įkelia įmonę (naujienų juostoje ir pagal ID)
    public static ArticleResponse From(Article article) =>
        new(
            article.Id,
            article.CompanyId,
            article.Company?.Name,
            article.Title,
            article.Url,
            article.SourceName,
            article.PublishedAt,
            article.Summary,
            article.Sentiment,
            article.ImportanceScore);
}
