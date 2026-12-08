using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryCompanyRepository : ICompanyRepository
{
    public List<Company> Companies { get; } = [];

    public List<OrganizationCompany> FollowedCompanies { get; } = [];

    public int UpdateCount { get; private set; }

    public Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Company>>(Companies);

    public Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Companies.SingleOrDefault(company => company.Id == id));

    public Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Company>>(
            Companies.SingleOrDefault(company => company.Id == companyId)?.Competitors ?? []);

    public Task<IReadOnlySet<int>> GetFollowedIdsAsync(int organizationId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<int>>(ForOrganization(organizationId)
            .Select(followed => followed.CompanyId)
            .ToHashSet());

    public Task<OrganizationCompany?> GetFollowedAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ForOrganization(organizationId).SingleOrDefault(followed => followed.CompanyId == companyId));

    public Task FollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default)
    {
        if (!ForOrganization(organizationId).Any(followed => followed.CompanyId == companyId))
        {
            FollowedCompanies.Add(new OrganizationCompany { OrganizationId = organizationId, CompanyId = companyId });
        }

        return Task.CompletedTask;
    }

    public Task UnfollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default)
    {
        FollowedCompanies.RemoveAll(followed =>
            followed.OrganizationId == organizationId && followed.CompanyId == companyId);
        return Task.CompletedTask;
    }

    public Task UpdateFollowedAsync(OrganizationCompany followedCompany, CancellationToken cancellationToken = default)
    {
        UpdateCount++;
        return Task.CompletedTask;
    }

    private IEnumerable<OrganizationCompany> ForOrganization(int organizationId) =>
        FollowedCompanies.Where(followed => followed.OrganizationId == organizationId);
}
