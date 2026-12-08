using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Services.Gemini;

/// <summary>
/// Naujienos analizės atsakymo schema, siunčiama Gemini kaip responseSchema.
/// Privalomi laukai: summary (tekstas), sentiment (Positive/Neutral/Negative), importance (sveikasis skaičius).
/// Tai pirma apsauga; AnalysisResponseParser (Core) vis tiek tikrina atsakymą – antra apsauga.
/// </summary>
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
