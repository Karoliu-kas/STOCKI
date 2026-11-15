namespace Stocki.Core.Analysis;

public sealed class AnalysisOptions
{
    public const string SectionName = "Analysis";

    /// <summary>
    /// Kiek kartų iš viso bandoma gauti teisingą AI atsakymą (1 bandymas + 2 pakartojimai).
    /// </summary>
    public int MaxAttempts { get; set; } = 3;
}
