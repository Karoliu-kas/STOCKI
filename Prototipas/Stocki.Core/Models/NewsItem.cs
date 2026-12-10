namespace Stocki.Core.Models;

public sealed record NewsItem(
    string Title,
    string? Description,
    string? Content,
    string Url,
    string? SourceName,
    DateTime PublishedAt)
{
    public int TextLength => (Description?.Length ?? 0) + (Content?.Length ?? 0);
}
