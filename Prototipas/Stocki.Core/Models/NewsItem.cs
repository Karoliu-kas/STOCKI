namespace Stocki.Core.Models;

/// <summary>
/// Naujiena, gauta iš išorinio šaltinio, dar neišanalizuota ir neišsaugota.
/// </summary>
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
