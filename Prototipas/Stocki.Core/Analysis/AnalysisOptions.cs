namespace Stocki.Core.Analysis;

public sealed class AnalysisOptions
{
    public const string SectionName = "Analysis";

    public int MaxAttempts { get; set; } = 3;
}
