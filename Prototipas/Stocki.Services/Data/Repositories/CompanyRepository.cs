using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

internal sealed class CompanyRepository(AppDbContext dbContext) : ICompanyRepository
{
    public async Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Companies
            .AsNoTracking()
            .OrderBy(company => company.Name)
            .ToListAsync(cancellationToken);

    public async Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await dbContext.Companies.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Company>> GetCompetitorsAsync(int companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Companies
            .AsNoTracking()
            .Where(company => company.Id == companyId)
            .SelectMany(company => company.Competitors)
            .OrderBy(competitor => competitor.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<int>> GetFollowedIdsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.Users
            .Where(user => user.Id == userId)
            .SelectMany(user => user.FollowedCompanies)
            .Select(company => company.Id)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public async Task FollowAsync(int userId, Company company, CancellationToken cancellationToken = default)
    {
        var user = await GetUserWithFollowedCompaniesAsync(userId, cancellationToken);

        if (user.FollowedCompanies.Any(followed => followed.Id == company.Id))
        {
            return;
        }

        user.FollowedCompanies.Add(company);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UnfollowAsync(int userId, int companyId, CancellationToken cancellationToken = default)
    {
        var user = await GetUserWithFollowedCompaniesAsync(userId, cancellationToken);
        var company = user.FollowedCompanies.FirstOrDefault(followed => followed.Id == companyId);

        if (company is null)
        {
            return;
        }

        user.FollowedCompanies.Remove(company);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Company company, CancellationToken cancellationToken = default)
    {
        dbContext.Companies.Update(company);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<User> GetUserWithFollowedCompaniesAsync(int userId, CancellationToken cancellationToken) =>
        dbContext.Users
            .Include(user => user.FollowedCompanies)
            .SingleAsync(user => user.Id == userId, cancellationToken);
}
