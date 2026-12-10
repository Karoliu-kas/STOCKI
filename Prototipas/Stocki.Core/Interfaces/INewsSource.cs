using Stocki.Core.Exceptions;
using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface INewsSource
{
    Task<IReadOnlyList<NewsItem>> GetLatestAsync(
        string query,
        DateTime? publishedAfter,
        CancellationToken cancellationToken = default);
}
