using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class FakeNewsAnalyzer : INewsAnalyzer
{
    public static readonly NewsAnalysis DefaultAnalysis = new("Santrauka.", Sentiment.Positive, 7);

    public bool ShouldFail { get; set; }

    public List<string> AnalyzedUrls { get; } = [];

    public Task<NewsAnalysis?> AnalyzeAsync(NewsItem item, string companyName, CancellationToken cancellationToken = default)
    {
        AnalyzedUrls.Add(item.Url);
        return Task.FromResult(ShouldFail ? null : DefaultAnalysis);
    }
}
