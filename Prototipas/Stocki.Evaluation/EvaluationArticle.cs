namespace Stocki.Evaluation;

/// <summary>
/// Vienas vertinimo pavyzdys iš evaluation/articles.json.
/// ExpectedSentiment – žmogaus (mano) nustatytas tonas: Positive, Neutral arba Negative.
/// </summary>
public sealed record EvaluationArticle(
    string Title,
    string? Description,
    string? Content,
    string Url,
    string Company,
    string ExpectedSentiment);
