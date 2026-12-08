using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

internal sealed class CompanyRepository : ICompanyRepository
{
    private readonly AppDbContext _dbContext;

    public CompanyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Companies
            .AsNoTracking()
            .OrderBy(company => company.Name)
            .ToListAsync(cancellationToken);

    public async Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Companies.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Companies
            .AsNoTracking()
            .Where(company => company.Id == companyId)
            .SelectMany(company => company.Competitors)
            .OrderBy(competitor => competitor.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<int>> GetFollowedIdsAsync(int organizationId, CancellationToken cancellationToken = default)
    {
        var ids = await ForOrganization(organizationId)
            .Select(followed => followed.CompanyId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public Task<OrganizationCompany?> GetFollowedAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default) =>
        ForOrganization(organizationId)
            .AsNoTracking()
            .Include(followed => followed.Company)
            .SingleOrDefaultAsync(followed => followed.CompanyId == companyId, cancellationToken);

    public async Task FollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default)
    {
        var alreadyFollowed = await ForOrganization(organizationId)
            .AnyAsync(followed => followed.CompanyId == companyId, cancellationToken);

        if (alreadyFollowed)
        {
            return;
        }

        _dbContext.OrganizationCompanies.Add(new OrganizationCompany
        {
            OrganizationId = organizationId,
            CompanyId = companyId
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UnfollowAsync(int organizationId, int companyId, CancellationToken cancellationToken = default)
    {
        // Trinama tik šios organizacijos eilutė – kitų organizacijų sekimas nepaliečiamas
        await ForOrganization(organizationId)
            .Where(followed => followed.CompanyId == companyId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task UpdateFollowedAsync(OrganizationCompany followedCompany, CancellationToken cancellationToken = default)
    {
        // Atnaujinamas tik LastFetchedAt ir tik šios organizacijos eilutėje
        await ForOrganization(followedCompany.OrganizationId)
            .Where(followed => followed.CompanyId == followedCompany.CompanyId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(followed => followed.LastFetchedAt, followedCompany.LastFetchedAt),
                cancellationToken);
    }

    private IQueryable<OrganizationCompany> ForOrganization(int organizationId) =>
        _dbContext.OrganizationCompanies.Where(followed => followed.OrganizationId == organizationId);
}
