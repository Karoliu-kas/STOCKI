using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Evaluation;

public sealed record EvaluationResult(EvaluationArticle Article, Sentiment ExpectedSentiment, AnalysisOutcome Outcome)
{
    public bool IsAnalyzed => Outcome.Analysis is not null;

    public bool SentimentMatches => Outcome.Analysis?.Sentiment == ExpectedSentiment;

    public bool WasRejectedByFilter => Outcome.RejectedByFilterCount > 0;
}
