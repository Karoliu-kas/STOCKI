using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Interfaces;
using Stocki.Core.News;

namespace Stocki.Api.Controllers;

/// <summary>
/// Organizacijos naujienos. Organizacijos ID visada imamas iš prisijungusio vartotojo (User.GetOrganizationId()),
/// todėl pakeitus ID užklausoje kitos organizacijos įrašas nerandamas ir grąžinama 404.
/// </summary>
[ApiController]
[Authorize]
public sealed class ArticlesController : ControllerBase
{
    private readonly ICompanyRepository _companyRepository;
    private readonly IArticleRepository _articleRepository;
    private readonly ArticleQueryService _articleQueryService;
    private readonly NewsFeedService _newsFeedService;

    public ArticlesController(
        ICompanyRepository companyRepository,
        IArticleRepository articleRepository,
        ArticleQueryService articleQueryService,
        NewsFeedService newsFeedService)
    {
        _companyRepository = companyRepository;
        _articleRepository = articleRepository;
        _articleQueryService = articleQueryService;
        _newsFeedService = newsFeedService;
    }

    [HttpGet("api/companies/{companyId:int}/articles")]
    public async Task<IReadOnlyList<ArticleResponse>> GetByCompany(int companyId, CancellationToken cancellationToken) =>
        await GetCompanyArticlesAsync(companyId, cancellationToken);

    // Rolė tikrinama serveryje: Viewer gauna 403, net jei mygtukas fronte būtų parodytas
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [HttpPost("api/companies/{companyId:int}/articles/refresh")]
    public async Task<ActionResult<NewsRefreshResponse>> Refresh(int companyId, CancellationToken cancellationToken)
    {
        var followedCompany = await _companyRepository.GetFollowedAsync(
            User.GetOrganizationId(), companyId, cancellationToken);

        if (followedCompany is null)
        {
            return Problem("Jūsų organizacija šios įmonės neseka.", statusCode: StatusCodes.Status404NotFound);
        }

        var result = await _newsFeedService.RefreshAsync(followedCompany, cancellationToken);
        var articles = await GetCompanyArticlesAsync(companyId, cancellationToken);

        return new NewsRefreshResponse(result.Status, NewsRefreshMessages.For(result), articles);
    }

    [HttpGet("api/articles/{id:int}")]
    public async Task<ActionResult<ArticleResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var article = await _articleRepository.GetByIdAsync(User.GetOrganizationId(), id, cancellationToken);

        // 404, o ne 403: kitos organizacijos naudotojas net nesužino, kad toks įrašas egzistuoja
        return article is null ? NotFound() : ArticleResponse.From(article);
    }

    [Authorize(Roles = AuthorizationRoles.Admin)]
    [HttpDelete("api/articles/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _articleRepository.DeleteAsync(User.GetOrganizationId(), id, cancellationToken);

        return deleted ? NoContent() : NotFound();
    }

    private async Task<IReadOnlyList<ArticleResponse>> GetCompanyArticlesAsync(int companyId, CancellationToken cancellationToken)
    {
        var articles = await _articleQueryService.GetCompanyArticlesAsync(
            User.GetOrganizationId(), companyId, cancellationToken);

        return articles.Select(ArticleResponse.From).ToList();
    }
}
