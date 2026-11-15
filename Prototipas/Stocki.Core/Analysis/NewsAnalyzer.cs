using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

/// <summary>
/// Siunčia naujieną AI modeliui ir kartoja bandymą, kol gaunamas teisingas atsakymas
/// arba išnaudojamas bandymų limitas.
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
        var prompt = AnalysisPrompt.Build(item, companyName);

        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            try
            {
                var response = await languageModel.GenerateJsonAsync(prompt, cancellationToken);

                if (AnalysisResponseParser.TryParse(response, out var analysis))
                {
                    return analysis;
                }

                logger.LogWarning(
                    "AI returned an invalid response for {Url} (attempt {Attempt}/{MaxAttempts})",
                    item.Url, attempt, _maxAttempts);
            }
            catch (LanguageModelException ex)
            {
                logger.LogWarning(
                    ex, "AI request failed for {Url} (attempt {Attempt}/{MaxAttempts})",
                    item.Url, attempt, _maxAttempts);
            }
        }

        logger.LogError("Could not analyze {Url} after {MaxAttempts} attempts", item.Url, _maxAttempts);
        return null;
    }
}
