using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface INewsAnalyzer
{
    Task<NewsAnalysis?> AnalyzeAsync(NewsItem item, string companyName, CancellationToken cancellationToken = default);
}
