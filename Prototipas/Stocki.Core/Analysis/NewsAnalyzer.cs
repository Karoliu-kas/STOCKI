using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

/// <summary>
/// Siunčia naujieną AI modeliui ir kartoja bandymą, kol gaunamas teisingas atsakymas
/// arba išnaudojamas bandymų limitas. Atsakymas atmetamas, jei:
/// 1) jis nėra JSON su visais privalomais laukais (AnalysisResponseParser);
/// 2) santraukoje yra skaičių, kurių nėra straipsnyje (SummaryNumberChecker – haliucinacijų filtras).
/// </summary>
public sealed class NewsAnalyzer(
    ILanguageModelClient languageModel,
    IOptions<AnalysisOptions> options,
    ILogger<NewsAnalyzer> logger) : INewsAnalyzer
{
    private readonly int _maxAttempts = options.Value.MaxAttempts;

    public async Task<NewsAnalysis?> AnalyzeAsync(
        NewsItem item,
        string companyName,
        CancellationToken cancellationToken = default)
    {
        var outcome = await AnalyzeWithDetailsAsync(item, companyName, cancellationToken);
        return outcome.Analysis;
    }

    public async Task<AnalysisOutcome> AnalyzeWithDetailsAsync(
        NewsItem item,
        string companyName,
        CancellationToken cancellationToken = default)
    {
        var prompt = AnalysisPrompt.Build(item, companyName);
        var invalidResponses = 0;
        var rejectedByFilter = 0;
        var serviceErrors = 0;

        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            try
            {
                var response = await languageModel.GenerateJsonAsync(prompt, cancellationToken);

                if (!AnalysisResponseParser.TryParse(response, out var analysis))
                {
                    invalidResponses++;
                    logger.LogWarning(
                        "AI returned an invalid response for {Url} (attempt {Attempt}/{MaxAttempts})",
                        item.Url, attempt, _maxAttempts);
                    continue;
                }

                var unsupportedNumbers = SummaryNumberChecker.FindUnsupportedNumbers(analysis.Summary, item);
                if (unsupportedNumbers.Count > 0)
                {
                    rejectedByFilter++;
                    logger.LogWarning(
                        "AI summary for {Url} contains numbers not found in the article: {Numbers} (attempt {Attempt}/{MaxAttempts})",
                        item.Url, string.Join(", ", unsupportedNumbers), attempt, _maxAttempts);
                    continue;
                }

                return new AnalysisOutcome(analysis, attempt, invalidResponses, rejectedByFilter, serviceErrors);
            }
            catch (LanguageModelException ex)
            {
                serviceErrors++;
                logger.LogWarning(
                    ex, "AI request failed for {Url} (attempt {Attempt}/{MaxAttempts})",
                    item.Url, attempt, _maxAttempts);
            }
        }

        logger.LogError("Could not analyze {Url} after {MaxAttempts} attempts", item.Url, _maxAttempts);
        return new AnalysisOutcome(null, _maxAttempts, invalidResponses, rejectedByFilter, serviceErrors);
    }
}
