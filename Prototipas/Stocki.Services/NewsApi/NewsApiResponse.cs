namespace Stocki.Services.NewsApi;

// NewsAPI JSON atsakymo struktūra: https://newsapi.org/docs/endpoints/everything

internal sealed record NewsApiResponse(
    string? Status,
    string? Code,
    string? Message,
    List<NewsApiArticle>? Articles);

internal sealed record NewsApiArticle(
    NewsApiSource? Source,
    string? Title,
    string? Description,
    string? Url,
    DateTime? PublishedAt,
    string? Content);

internal sealed record NewsApiSource(string? Name);
