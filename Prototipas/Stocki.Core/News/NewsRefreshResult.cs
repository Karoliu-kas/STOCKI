namespace Stocki.Core.News;

public enum NewsRefreshStatus
{
    Updated,
    NoNewArticles,
    RecentlyRefreshed,
    SourceUnavailable,
    SourceRateLimited,
    AnalysisFailed
}

public sealed record NewsRefreshResult(NewsRefreshStatus Status, int AddedCount = 0, int FailedCount = 0);
