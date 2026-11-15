using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface INewsAnalyzer
{
    /// <summary>
    /// Išanalizuoja naujieną. Grąžina null, jei per visus bandymus nepavyko gauti teisingo atsakymo.
    /// </summary>
    Task<NewsAnalysis?> AnalyzeAsync(NewsItem item, string companyName, CancellationToken cancellationToken = default);
}
