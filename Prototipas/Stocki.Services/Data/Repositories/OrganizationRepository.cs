using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

internal sealed class OrganizationRepository : IOrganizationRepository
{
    private readonly AppDbContext _dbContext;

    public OrganizationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Organization?> GetByIdAsync(int organizationId, CancellationToken cancellationToken = default) =>
        _dbContext.Organizations
            .AsNoTracking()
            .SingleOrDefaultAsync(organization => organization.Id == organizationId, cancellationToken);

    public async Task UpdateMinImportanceScoreAsync(
        int organizationId,
        int minImportanceScore,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Organizations
            .Where(organization => organization.Id == organizationId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(organization => organization.MinImportanceScore, minImportanceScore),
                cancellationToken);
    }
}
