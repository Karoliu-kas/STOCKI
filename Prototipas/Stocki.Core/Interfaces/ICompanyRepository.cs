using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface ICompanyRepository
{
    // --- Bendras katalogas (vienodas visoms organizacijoms) ---

    Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default);

    // --- Organizacijos sekamos įmonės (visada filtruojama pagal organizationId) ---

    Task<IReadOnlySet<int>> GetFollowedIdsAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grąžina organizacijos sekamą įmonę kartu su atnaujinimo būsena, arba null, jei organizacija jos neseka.
    /// </summary>
    Task<OrganizationCompany?> GetFollowedAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default);

    Task FollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default);

    Task UnfollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Išsaugo sekamos įmonės atnaujinimo būseną (LastFetchedAt).
    /// </summary>
    Task UpdateFollowedAsync(OrganizationCompany followedCompany, CancellationToken cancellationToken = default);
}
