using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryArticleRepository : IArticleRepository
{
    public List<Article> Articles { get; } = [];

    public Task<IReadOnlyList<Article>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Article>>(ForCompany(companyId)
            .OrderByDescending(article => article.PublishedAt)
            .ToList());

    public Task<IReadOnlySet<string>> GetExistingUrlsAsync(
        int companyId,
        IEnumerable<string> urls,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<string>>(ForCompany(companyId)
            .Select(article => article.Url)
            .Intersect(urls)
            .ToHashSet());

    public Task<DateTime?> GetLatestPublishedAtAsync(int companyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ForCompany(companyId).Max(article => (DateTime?)article.PublishedAt));

    public Task AddRangeAsync(IEnumerable<Article> articles, CancellationToken cancellationToken = default)
    {
        Articles.AddRange(articles);
        return Task.CompletedTask;
    }

    private IEnumerable<Article> ForCompany(int companyId) =>
        Articles.Where(article => article.CompanyId == companyId);
}
