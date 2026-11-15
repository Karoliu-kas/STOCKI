using Stocki.Core.News;

namespace Stocki.Api.Contracts;

/// <summary>
/// Sisteminiai pranešimai vartotojui pagal naujienų atnaujinimo rezultatą.
/// </summary>
public static class NewsRefreshMessages
{
    public static string For(NewsRefreshResult result) => result.Status switch
    {
        NewsRefreshStatus.Updated when result.FailedCount > 0 =>
            $"Gauta naujų naujienų: {result.AddedCount}. Dalies naujienų ({result.FailedCount}) nepavyko automatiškai apdoroti.",
        NewsRefreshStatus.Updated => $"Gauta naujų naujienų: {result.AddedCount}.",
        NewsRefreshStatus.NoNewArticles => "Šiuo metu nėra aktualių naujienų.",
        NewsRefreshStatus.RecentlyRefreshed => "Naujienos buvo atnaujintos neseniai. Bandykite po kelių minučių.",
        NewsRefreshStatus.SourceUnavailable => "Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.",
        NewsRefreshStatus.SourceRateLimited => "Pasiektas naujienų užklausų limitas. Bandykite vėliau.",
        NewsRefreshStatus.AnalysisFailed => "Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.",
        _ => throw new ArgumentOutOfRangeException(nameof(result), result.Status, "Unknown refresh status")
    };
}
