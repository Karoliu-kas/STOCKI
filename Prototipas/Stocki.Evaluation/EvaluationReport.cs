using System.Globalization;
using System.Text;

namespace Stocki.Evaluation;

/// <summary>
/// Rezultatų išvedimas: lentelė konsolėje, CSV failas ir bendri rodikliai.
/// </summary>
public static class EvaluationReport
{
    private const int SummaryColumnWidth = 60;

    public static void PrintTable(IReadOnlyList<EvaluationResult> results)
    {
        Console.WriteLine();
        Console.WriteLine($"{"Nr.",-4}{"Įmonė",-12}{"Mano tonas",-12}{"AI tonas",-12}{"Sutapo",-8}{"Svarba",-8}{"Bandymų",-9}{"Filtras",-9}Santrauka");
        Console.WriteLine(new string('-', 140));

        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            Console.WriteLine(
                $"{index + 1,-4}{Truncate(result.Article.Company, 11),-12}{result.ExpectedSentiment,-12}" +
                $"{AiSentiment(result),-12}{YesNo(result.SentimentMatches),-8}{Importance(result),-8}" +
                $"{result.Outcome.Attempts,-9}{YesNo(result.WasRejectedByFilter),-9}" +
                $"{Truncate(result.Outcome.Analysis?.Summary ?? "(neišanalizuota)", SummaryColumnWidth)}");
        }
    }

    public static void PrintSummary(IReadOnlyList<EvaluationResult> results)
    {
        var total = results.Count;
        var matched = results.Count(result => result.SentimentMatches);
        var rejected = results.Count(result => result.WasRejectedByFilter);
        var failed = results.Count(result => !result.IsAnalyzed);
        var averageAttempts = results.Average(result => result.Outcome.Attempts);

        Console.WriteLine();
        Console.WriteLine($"Įvertinta straipsnių: {total}");
        Console.WriteLine($"Tono sutapimas: {matched}/{total} ({Percent(matched, total)} %)");
        Console.WriteLine($"Bent kartą atmesta haliucinacijų filtro: {rejected}/{total} ({Percent(rejected, total)} %)");
        Console.WriteLine($"Nepavyko išanalizuoti per visus bandymus: {failed}/{total} ({Percent(failed, total)} %)");
        Console.WriteLine($"Vidutinis bandymų skaičius: {averageAttempts.ToString("0.00", CultureInfo.InvariantCulture)}");
    }

    public static async Task WriteCsvAsync(string path, IReadOnlyList<EvaluationResult> results)
    {
        var builder = new StringBuilder();
        builder.AppendLine("nr;company;title;url;expected_sentiment;ai_sentiment;matched;importance;attempts;" +
            "invalid_json;rejected_by_filter;service_errors;analyzed;summary");

        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var outcome = result.Outcome;
            string[] columns =
            [
                (index + 1).ToString(CultureInfo.InvariantCulture),
                result.Article.Company,
                result.Article.Title,
                result.Article.Url,
                result.ExpectedSentiment.ToString(),
                AiSentiment(result),
                YesNo(result.SentimentMatches),
                Importance(result),
                outcome.Attempts.ToString(CultureInfo.InvariantCulture),
                outcome.InvalidResponseCount.ToString(CultureInfo.InvariantCulture),
                outcome.RejectedByFilterCount.ToString(CultureInfo.InvariantCulture),
                outcome.ServiceErrorCount.ToString(CultureInfo.InvariantCulture),
                YesNo(result.IsAnalyzed),
                outcome.Analysis?.Summary ?? string.Empty
            ];
            builder.AppendLine(string.Join(';', columns.Select(EscapeCsv)));
        }

        // UTF-8 su BOM, kad Excel teisingai rodytų lietuviškas raides; skyriklis ";" tinka lietuviškam Excel
        await File.WriteAllTextAsync(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string AiSentiment(EvaluationResult result) =>
        result.Outcome.Analysis?.Sentiment.ToString() ?? "-";

    private static string Importance(EvaluationResult result) =>
        result.Outcome.Analysis?.ImportanceScore.ToString(CultureInfo.InvariantCulture) ?? "-";

    private static string YesNo(bool value) => value ? "taip" : "ne";

    private static string Percent(int part, int total) =>
        total == 0 ? "0" : (100.0 * part / total).ToString("0.0", CultureInfo.InvariantCulture);

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..(maxLength - 1)] + "…";

    private static string EscapeCsv(string value) =>
        value.Contains(';') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
