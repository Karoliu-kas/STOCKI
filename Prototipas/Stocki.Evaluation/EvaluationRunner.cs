using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Evaluation;

public sealed class EvaluationRunner
{
    private readonly NewsAnalyzer _analyzer;
    private readonly TimeSpan _delayBetweenArticles;

    public EvaluationRunner(NewsAnalyzer analyzer, TimeSpan delayBetweenArticles)
    {
        _analyzer = analyzer;
        _delayBetweenArticles = delayBetweenArticles;
    }

    public async Task<IReadOnlyList<EvaluationResult>> RunAsync(
        IReadOnlyList<(EvaluationArticle Article, Sentiment Expected)> articles,
        CancellationToken cancellationToken = default)
    {
        var results = new List<EvaluationResult>();

        for (var index = 0; index < articles.Count; index++)
        {
            var (article, expected) = articles[index];
            Console.WriteLine($"[{index + 1}/{articles.Count}] {article.Company}: {article.Title}");

            var outcome = await _analyzer.AnalyzeWithDetailsAsync(ToNewsItem(article), article.Company, cancellationToken);
            results.Add(new EvaluationResult(article, expected, outcome));

            if (index < articles.Count - 1)
            {
                await Task.Delay(_delayBetweenArticles, cancellationToken);
            }
        }

        return results;
    }

    private static NewsItem ToNewsItem(EvaluationArticle article) => new(
        Title: article.Title,
        Description: article.Description,
        Content: article.Content,
        Url: article.Url,
        SourceName: "Stocki.Evaluation",
        PublishedAt: DateTime.UtcNow);
}
