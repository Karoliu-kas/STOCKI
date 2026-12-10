namespace Stocki.Evaluation;

public sealed record EvaluationArticle(
    string Title,
    string? Description,
    string? Content,
    string Url,
    string Company,
    string ExpectedSentiment);
