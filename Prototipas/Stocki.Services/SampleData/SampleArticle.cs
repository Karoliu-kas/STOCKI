namespace Stocki.Services.SampleData;

internal sealed record SampleArticle(
    string Keyword,
    string Slug,
    string Title,
    string Description,
    string? Content,
    int HoursAgo);
