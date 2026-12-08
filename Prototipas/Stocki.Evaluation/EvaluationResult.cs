using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Evaluation;

/// <summary>
/// Vieno straipsnio vertinimo rezultatas: ką nustatė žmogus ir ką grąžino AI.
/// </summary>
public sealed record EvaluationResult(EvaluationArticle Article, Sentiment ExpectedSentiment, AnalysisOutcome Outcome)
{
    public bool IsAnalyzed => Outcome.Analysis is not null;

    public bool SentimentMatches => Outcome.Analysis?.Sentiment == ExpectedSentiment;

    // Bent vienas bandymas buvo atmestas haliucinacijų filtro (santraukoje skaičius, kurio nėra straipsnyje)
    public bool WasRejectedByFilter => Outcome.RejectedByFilterCount > 0;
}
