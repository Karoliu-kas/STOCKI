using Microsoft.Extensions.Time.Testing;
using Stocki.Services.SampleData;

namespace Stocki.Tests.Services;

public sealed class SampleNewsSourceTests
{
    private static readonly DateTime Now = new(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc);

    private readonly SampleNewsSource _source = new(new FakeTimeProvider(Now));

    [Fact]
    public async Task GetLatestAsync_CompanyQuery_ReturnsOnlyThatCompanyNews()
    {
        var items = await _source.GetLatestAsync("Nvidia AND (stock OR shares)", publishedAfter: null);

        Assert.NotEmpty(items);
        Assert.All(items, item => Assert.Contains("Nvidia", item.Title));
    }

    [Fact]
    public async Task GetLatestAsync_WithPublishedAfter_ReturnsOnlyNewerNews()
    {
        var publishedAfter = Now.AddHours(-12);

        var items = await _source.GetLatestAsync("Apple", publishedAfter);

        Assert.NotEmpty(items);
        Assert.All(items, item => Assert.True(item.PublishedAt > publishedAfter));
    }

    [Fact]
    public async Task GetLatestAsync_UnknownCompany_ReturnsNoNews()
    {
        var items = await _source.GetLatestAsync("Unknown Company", publishedAfter: null);

        Assert.Empty(items);
    }

    [Fact]
    public void SampleArticles_EveryArticle_HasUniqueUrl()
    {
        var urls = SampleArticles.All.Select(article => article.Slug).ToList();

        Assert.Equal(urls.Count, urls.Distinct().Count());
    }
}
