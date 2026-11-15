using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

internal sealed class ArticleRepository(AppDbContext dbContext) : IArticleRepository
{
    public async Task<IReadOnlyList<Article>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Articles
            .AsNoTracking()
            .Where(article => article.CompanyId == companyId)
            .OrderByDescending(article => article.PublishedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default)
    {
        var urlList = urls.ToList();

        var existing = await dbContext.Articles
            .Where(article => article.CompanyId == companyId && urlList.Contains(article.Url))
            .Select(article => article.Url)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    public Task<DateTime?> GetLatestPublishedAtAsync(int companyId, CancellationToken cancellationToken = default) =>
        dbContext.Articles
            .Where(article => article.CompanyId == companyId)
            .MaxAsync(article => (DateTime?)article.PublishedAt, cancellationToken);

    public async Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default)
    {
        dbContext.Articles.AddRange(articles);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
