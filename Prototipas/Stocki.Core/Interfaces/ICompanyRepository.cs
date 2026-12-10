using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<int>> GetFollowedIdsAsync(int organizationId, CancellationToken cancellationToken = default);

    Task<OrganizationCompany?> GetFollowedAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default);

    Task FollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default);

    Task UnfollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default);

    Task UpdateFollowedAsync(OrganizationCompany followedCompany, CancellationToken cancellationToken = default);
}
