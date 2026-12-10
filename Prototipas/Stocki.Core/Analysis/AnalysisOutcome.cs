using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

public sealed record AnalysisOutcome(
    NewsAnalysis? Analysis,
    int Attempts,
    int InvalidResponseCount,
    int RejectedByFilterCount,
    int ServiceErrorCount);
