using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryCompanyRepository : ICompanyRepository
{
    private readonly Dictionary<int, HashSet<int>> _followedByUser = [];

    public List<Company> Companies { get; } = [];

    public int UpdateCount { get; private set; }

    public Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Company>>(Companies);

    public Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Companies.SingleOrDefault(company => company.Id == id));

    public Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Company>>(
            Companies.SingleOrDefault(company => company.Id == companyId)?.Competitors ?? []);

    public Task<IReadOnlySet<int>> GetFollowedIdsAsync(int userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<int>>(FollowedBy(userId));

    public Task FollowAsync(int userId, Company company, CancellationToken cancellationToken = default)
    {
        FollowedBy(userId).Add(company.Id);
        return Task.CompletedTask;
    }

    public Task UnfollowAsync(int userId, int companyId, CancellationToken cancellationToken = default)
    {
        FollowedBy(userId).Remove(companyId);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Company company, CancellationToken cancellationToken = default)
    {
        UpdateCount++;
        return Task.CompletedTask;
    }

    private HashSet<int> FollowedBy(int userId)
    {
        if (!_followedByUser.TryGetValue(userId, out var followed))
        {
            followed = [];
            _followedByUser[userId] = followed;
        }

        return followed;
    }
}
