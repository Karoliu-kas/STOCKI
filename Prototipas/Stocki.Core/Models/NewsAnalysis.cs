namespace Stocki.Core.Models;

/// <summary>
/// Patikrintas AI analizės rezultatas.
/// </summary>
public sealed record NewsAnalysis(string Summary, Sentiment Sentiment, int ImportanceScore)
{
    public const int MinImportanceScore = 1;
    public const int MaxImportanceScore = 10;
}
