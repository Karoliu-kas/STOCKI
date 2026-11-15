using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

/// <summary>
/// Patikrina AI atsakymą: jis turi būti JSON objektas su visais privalomais laukais.
/// </summary>
public static class AnalysisResponseParser
{
    private const string SummaryField = "summary";
    private const string SentimentField = "sentiment";
    private const string ImportanceField = "importance";

    public static bool TryParse(string? json, [NotNullWhen(true)] out NewsAnalysis? analysis)
    {
        analysis = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !TryGetSummary(root, out var summary)
                || !TryGetSentiment(root, out var sentiment)
                || !TryGetImportance(root, out var importance))
            {
                return false;
            }

            analysis = new NewsAnalysis(summary, sentiment, importance);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryGetSummary(JsonElement root, out string summary)
    {
        summary = string.Empty;

        if (!root.TryGetProperty(SummaryField, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        summary = element.GetString()!.Trim();
        return summary.Length > 0;
    }

    private static bool TryGetSentiment(JsonElement root, out Sentiment sentiment)
    {
        sentiment = default;

        if (!root.TryGetProperty(SentimentField, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var value = element.GetString();

        // Lyginama tik su enum pavadinimais, kad skaičiai ("1") nebūtų priimti kaip emocija
        foreach (var candidate in Enum.GetValues<Sentiment>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                sentiment = candidate;
                return true;
            }
        }

        return false;
    }

    private static bool TryGetImportance(JsonElement root, out int importance)
    {
        importance = 0;

        return root.TryGetProperty(ImportanceField, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out importance)
            && importance is >= NewsAnalysis.MinImportanceScore and <= NewsAnalysis.MaxImportanceScore;
    }
}
