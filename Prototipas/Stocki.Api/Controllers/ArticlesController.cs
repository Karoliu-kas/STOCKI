using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Core.Interfaces;
using Stocki.Core.News;

namespace Stocki.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/companies/{companyId:int}/articles")]
public sealed class ArticlesController(
    ICompanyRepository companyRepository,
    IArticleRepository articleRepository,
    NewsFeedService newsFeedService) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ArticleResponse>> GetAll(int companyId, CancellationToken cancellationToken) =>
        await GetArticlesAsync(companyId, cancellationToken);

    [HttpPost("refresh")]
    public async Task<ActionResult<NewsRefreshResponse>> Refresh(int companyId, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(companyId, cancellationToken);

        if (company is null)
        {
            return NotFound();
        }

        var result = await newsFeedService.RefreshAsync(company, cancellationToken);
        var articles = await GetArticlesAsync(companyId, cancellationToken);

        return new NewsRefreshResponse(result.Status, NewsRefreshMessages.For(result), articles);
    }

    private async Task<IReadOnlyList<ArticleResponse>> GetArticlesAsync(int companyId, CancellationToken cancellationToken)
    {
        var articles = await articleRepository.GetByCompanyAsync(companyId, cancellationToken);
        return articles.Select(ArticleResponse.From).ToList();
    }
}
