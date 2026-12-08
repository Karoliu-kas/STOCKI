using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryOrganizationRepository : IOrganizationRepository
{
    public List<Organization> Organizations { get; } = [];

    public Task<Organization?> GetByIdAsync(int organizationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Organizations.SingleOrDefault(organization => organization.Id == organizationId));

    public Task UpdateMinImportanceScoreAsync(
        int organizationId,
        int minImportanceScore,
        CancellationToken cancellationToken = default)
    {
        var organization = Organizations.Single(organization => organization.Id == organizationId);
        organization.MinImportanceScore = minImportanceScore;
        return Task.CompletedTask;
    }
}
