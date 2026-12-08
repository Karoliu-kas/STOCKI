using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.News;

/// <summary>
/// Naujienų skaitymas organizacijos kontekste. Čia pritaikomas kliento nustatymas MinImportanceScore:
/// grąžinamos tik naujienos, kurių svarbos balas ne mažesnis už organizacijos slenkstį.
/// </summary>
public sealed class ArticleQueryService
{
    public const int FeedSize = 50;

    private readonly IArticleRepository _articleRepository;
    private readonly IOrganizationRepository _organizationRepository;

    public ArticleQueryService(IArticleRepository articleRepository, IOrganizationRepository organizationRepository)
    {
        _articleRepository = articleRepository;
        _organizationRepository = organizationRepository;
    }

    public async Task<IReadOnlyList<Article>> GetFeedAsync(int organizationId, CancellationToken cancellationToken = default)
    {
        var minImportanceScore = await GetMinImportanceScoreAsync(organizationId, cancellationToken);

        return await _articleRepository.GetFeedAsync(organizationId, minImportanceScore, FeedSize, cancellationToken);
    }

    public async Task<IReadOnlyList<Article>> GetCompanyArticlesAsync(
        int organizationId,
        int companyId,
        CancellationToken cancellationToken = default)
    {
        var minImportanceScore = await GetMinImportanceScoreAsync(organizationId, cancellationToken);

        return await _articleRepository.GetByCompanyAsync(
            organizationId, companyId, minImportanceScore, cancellationToken);
    }

    private async Task<int> GetMinImportanceScoreAsync(int organizationId, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        return organization?.MinImportanceScore ?? Organization.DefaultMinImportanceScore;
    }
}
