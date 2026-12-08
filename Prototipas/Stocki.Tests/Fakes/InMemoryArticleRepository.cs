using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

/// <summary>
/// Atkartoja tikros saugyklos taisyklę: kiekvienas metodas mato tik nurodytos organizacijos naujienas.
/// </summary>
internal sealed class InMemoryArticleRepository : IArticleRepository
{
    public List<Article> Articles { get; } = [];

    public Task<IReadOnlyList<Article>> GetByCompanyAsync(
        int organizationId,
        int companyId,
        int minImportanceScore,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Article>>(ForCompany(organizationId, companyId)
            .Where(article => article.ImportanceScore >= minImportanceScore)
            .OrderByDescending(article => article.PublishedAt)
            .ToList());

    public Task<IReadOnlyList<Article>> GetFeedAsync(
        int organizationId,
        int minImportanceScore,
        int maxCount,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Article>>(ForOrganization(organizationId)
            .Where(article => article.ImportanceScore >= minImportanceScore)
            .OrderByDescending(article => article.PublishedAt)
            .Take(maxCount)
            .ToList());

    public Task<Article?> GetByIdAsync(int organizationId, int articleId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ForOrganization(organizationId).SingleOrDefault(article => article.Id == articleId));

    public Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int organizationId,
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<string>>(ForCompany(organizationId, companyId)
            .Select(article => article.Url)
            .Intersect(urls)
            .ToHashSet());

    public Task<DateTime?> GetLatestPublishedAtAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ForCompany(organizationId, companyId).Max(article => (DateTime?)article.PublishedAt));

    public Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default)
    {
        Articles.AddRange(articles);
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(int organizationId, int articleId, CancellationToken cancellationToken = default)
    {
        var article = ForOrganization(organizationId).SingleOrDefault(article => article.Id == articleId);

        return Task.FromResult(article is not null && Articles.Remove(article));
    }

    private IEnumerable<Article> ForOrganization(int organizationId) =>
        Articles.Where(article => article.OrganizationId == organizationId);

    private IEnumerable<Article> ForCompany(int organizationId, int companyId) =>
        ForOrganization(organizationId).Where(article => article.CompanyId == companyId);
}
