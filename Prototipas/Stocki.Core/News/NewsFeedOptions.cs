namespace Stocki.Core.News;

public sealed class NewsFeedOptions
{
    public const string SectionName = "NewsFeed";

    public TimeSpan RefreshCooldown { get; set; } = TimeSpan.FromMinutes(15);

    public int MaxArticlesPerRefresh { get; set; } = 5;

    public int MinTextLength { get; set; } = 100;
}
