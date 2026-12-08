using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(int organizationId, CancellationToken cancellationToken = default);

    Task UpdateMinImportanceScoreAsync(
        int organizationId,
        int minImportanceScore,
        CancellationToken cancellationToken = default);
}
