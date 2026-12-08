using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

/// <summary>
/// Naujienų saugykla. Kiekvienas metodas gauna organizationId ir dirba TIK su tos organizacijos naujienomis.
/// </summary>
public interface IArticleRepository
{
    /// <summary>
    /// Grąžina organizacijos naujienas apie įmonę, kurių svarba ne mažesnė už minImportanceScore. Naujausios pirmos.
    /// </summary>
    Task<IReadOnlyList<Article>> GetByCompanyAsync(
        int organizationId,
        int companyId,
        int minImportanceScore,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Bendra organizacijos naujienų juosta: visų jos sekamų įmonių naujienos (su įmone), naujausios pirmos.
    /// </summary>
    Task<IReadOnlyList<Article>> GetFeedAsync(
        int organizationId,
        int minImportanceScore,
        int maxCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Grąžina naujieną, jei ji priklauso organizacijai, kitaip – null.
    /// </summary>
    Task<Article?> GetByIdAsync(int organizationId, int articleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Iš pateiktų URL grąžina tuos, kurie šios organizacijos šiai įmonei jau išsaugoti.
    /// </summary>
    Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int organizationId,
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Naujausios organizacijos išsaugotos įmonės naujienos paskelbimo data (null – naujienų dar nėra).
    /// </summary>
    Task<DateTime?> GetLatestPublishedAtAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ištrina naujieną. Grąžina false, jei tokios naujienos šioje organizacijoje nėra.
    /// </summary>
    Task<bool> DeleteAsync(int organizationId, int articleId, CancellationToken cancellationToken = default);
}
