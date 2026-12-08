using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

/// <summary>
/// Kiekviena užklausa prasideda nuo ForOrganization(...) – taip neįmanoma netyčia
/// paimti kitos organizacijos naujienų, net jei žinomas jų ID.
/// </summary>
internal sealed class ArticleRepository : IArticleRepository
{
    private readonly AppDbContext _dbContext;

    public ArticleRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Article>> GetByCompanyAsync(
        int organizationId,
        int companyId,
        int minImportanceScore,
        CancellationToken cancellationToken = default) =>
        await ForOrganization(organizationId)
            .AsNoTracking()
            .Where(article => article.CompanyId == companyId && article.ImportanceScore >= minImportanceScore)
            .OrderByDescending(article => article.PublishedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Article>> GetFeedAsync(
        int organizationId,
        int minImportanceScore,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        // Į juostą patenka tik tų įmonių naujienos, kurias organizacija seka dabar
        var followedCompanyIds = _dbContext.OrganizationCompanies
            .Where(followed => followed.OrganizationId == organizationId)
            .Select(followed => followed.CompanyId);

        return await ForOrganization(organizationId)
            .AsNoTracking()
            .Include(article => article.Company)
            .Where(article => followedCompanyIds.Contains(article.CompanyId)
                && article.ImportanceScore >= minImportanceScore)
            .OrderByDescending(article => article.PublishedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
    }

    public Task<Article?> GetByIdAsync(int organizationId, int articleId, CancellationToken cancellationToken = default) =>
        ForOrganization(organizationId)
            .AsNoTracking()
            .Include(article => article.Company)
            .SingleOrDefaultAsync(article => article.Id == articleId, cancellationToken);

    public async Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int organizationId,
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default)
    {
        var urlList = urls.ToList();

        var existing = await ForOrganization(organizationId)
            .Where(article => article.CompanyId == companyId && urlList.Contains(article.Url))
            .Select(article => article.Url)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    public Task<DateTime?> GetLatestPublishedAtAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default) =>
        ForOrganization(organizationId)
            .Where(article => article.CompanyId == companyId)
            .MaxAsync(article => (DateTime?)article.PublishedAt, cancellationToken);

    public async Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default)
    {
        _dbContext.Articles.AddRange(articles);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int organizationId, int articleId, CancellationToken cancellationToken = default)
    {
        var deletedCount = await ForOrganization(organizationId)
            .Where(article => article.Id == articleId)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedCount > 0;
    }

    private IQueryable<Article> ForOrganization(int organizationId) =>
        _dbContext.Articles.Where(article => article.OrganizationId == organizationId);
}
