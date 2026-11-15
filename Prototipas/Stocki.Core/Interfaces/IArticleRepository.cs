using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface IArticleRepository
{
    /// <summary>
    /// Grąžina įmonės naujienas, naujausios pirmos.
    /// </summary>
    Task<IReadOnlyList<Article>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Iš pateiktų URL grąžina tuos, kurie šiai įmonei jau išsaugoti.
    /// </summary>
    Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Naujausios išsaugotos įmonės naujienos paskelbimo data (null – naujienų dar nėra).
    /// </summary>
    Task<DateTime?> GetLatestPublishedAtAsync(int companyId, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default);
}
