using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<int>> GetFollowedIdsAsync(int userId, CancellationToken cancellationToken = default);

    Task FollowAsync(int userId, Company company, CancellationToken cancellationToken = default);

    Task UnfollowAsync(int userId, int companyId, CancellationToken cancellationToken = default);

    Task UpdateAsync(Company company, CancellationToken cancellationToken = default);
}
