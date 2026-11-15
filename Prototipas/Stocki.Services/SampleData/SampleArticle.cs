namespace Stocki.Services.SampleData;

/// <summary>
/// Pavyzdinė naujiena. Keyword nurodo, kurios įmonės paieškos užklausai ji tinka.
/// </summary>
internal sealed record SampleArticle(
    string Keyword,
    string Slug,
    string Title,
    string Description,
    string? Content,
    int HoursAgo);
