using Stocki.Core.News;

namespace Stocki.Api.Contracts;

public sealed record NewsRefreshResponse(
    NewsRefreshStatus Status,
    string Message,
    IReadOnlyList<ArticleResponse> Articles);
