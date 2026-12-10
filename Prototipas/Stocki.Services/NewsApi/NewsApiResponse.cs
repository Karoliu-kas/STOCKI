namespace Stocki.Services.NewsApi;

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
