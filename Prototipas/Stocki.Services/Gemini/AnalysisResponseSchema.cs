using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Services.Gemini;

internal static class AnalysisResponseSchema
{
    public static readonly GeminiSchema Instance = new(
        Type: "OBJECT",
        Properties: new Dictionary<string, GeminiSchema>
        {
            [AnalysisResponseParser.SummaryField] = new("STRING"),
            [AnalysisResponseParser.SentimentField] = new("STRING", Enum: Enum.GetNames<Sentiment>().ToList()),
            [AnalysisResponseParser.ImportanceField] = new("INTEGER")
        },
        Required:
        [
            AnalysisResponseParser.SummaryField,
            AnalysisResponseParser.SentimentField,
            AnalysisResponseParser.ImportanceField
        ]);
}
