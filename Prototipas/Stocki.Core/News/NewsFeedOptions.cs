namespace Stocki.Core.News;

public sealed class NewsFeedOptions
{
    public const string SectionName = "NewsFeed";

    /// <summary>
    /// Minimalus laiko tarpas tarp dviejų tos pačios įmonės atnaujinimų (saugo NewsAPI užklausų limitą).
    /// </summary>
    public TimeSpan RefreshCooldown { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Kiek daugiausiai naujienų analizuojama per vieną atnaujinimą.
    /// </summary>
    public int MaxArticlesPerRefresh { get; set; } = 5;

    /// <summary>
    /// Trumpesnės naujienos (aprašymas + turinys) laikomos netinkamomis analizei.
    /// </summary>
    public int MinTextLength { get; set; } = 100;
}
