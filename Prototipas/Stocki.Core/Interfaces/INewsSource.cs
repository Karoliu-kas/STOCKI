using Stocki.Core.Exceptions;
using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface INewsSource
{
    /// <summary>
    /// Grąžina naujausias naujienas pagal paieškos užklausą.
    /// </summary>
    /// <param name="query">Paieškos užklausa (pvz. įmonės pavadinimas).</param>
    /// <param name="publishedAfter">Jei nurodyta – tik naujienos, paskelbtos po šio laiko.</param>
    /// <exception cref="NewsSourceException">Kai šaltinis nepasiekiamas arba pasiektas užklausų limitas.</exception>
    Task<IReadOnlyList<NewsItem>> GetLatestAsync(
        string query,
        DateTime? publishedAfter,
        CancellationToken cancellationToken = default);
}
