using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface IArticleRepository
{
    Task<IReadOnlyList<Article>> GetByCompanyAsync(
        int organizationId,
        int companyId,
        int minImportanceScore,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Article>> GetFeedAsync(
        int organizationId,
        int minImportanceScore,
        int maxCount,
        CancellationToken cancellationToken = default);

    Task<Article?> GetByIdAsync(int organizationId, int articleId, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int organizationId,
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default);

    Task<DateTime?> GetLatestPublishedAtAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int organizationId, int articleId, CancellationToken cancellationToken = default);
}
