using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.News;

namespace Stocki.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/feed")]
public sealed class FeedController : ControllerBase
{
    private readonly ArticleQueryService _articleQueryService;

    public FeedController(ArticleQueryService articleQueryService)
    {
        _articleQueryService = articleQueryService;
    }

    [HttpGet]
    public async Task<IReadOnlyList<ArticleResponse>> Get(CancellationToken cancellationToken)
    {
        var articles = await _articleQueryService.GetFeedAsync(User.GetOrganizationId(), cancellationToken);

        return articles.Select(ArticleResponse.From).ToList();
    }
}
