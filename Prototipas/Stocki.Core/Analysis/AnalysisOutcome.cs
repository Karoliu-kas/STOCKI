using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

/// <summary>
/// Išsamus analizės rezultatas: pati analizė (null – nepavyko) ir kiek bandymų bei dėl ko jie buvo atmesti.
/// Naudojama AI kokybės vertinimui (Stocki.Evaluation) ir žurnalams.
/// </summary>
public sealed record AnalysisOutcome(
    NewsAnalysis? Analysis,
    int Attempts,
    int InvalidResponseCount,
    int RejectedByFilterCount,
    int ServiceErrorCount);
