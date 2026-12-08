using System.Net;
using Stocki.Services.Data;

namespace Stocki.Tests.Integration;

/// <summary>
/// Rolės: tas pats veiksmas Viewer'iui grąžina 403, o Admin'ui pavyksta. Tikrina serveris, ne frontas.
/// </summary>
public sealed class ApiRoleTests : IDisposable
{
    private const int AppleId = 1;
    private const int AmdId = 8; // neseka nė viena organizacija

    private readonly StockiApiFactory _factory = new();

    [Theory]
    [InlineData(SeedData.VuViewer, HttpStatusCode.Forbidden)]
    [InlineData(SeedData.VuAdmin, HttpStatusCode.NoContent)]
    public async Task DeleteArticle_DependsOnRole(string username, HttpStatusCode expectedStatus)
    {
        var article = await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/a");
        var client = await _factory.LoginAsync(username);

        var response = await client.DeleteAsync($"/api/articles/{article.Id}");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task DeleteArticle_Viewer_ArticleRemains()
    {
        var article = await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/a");
        var viewer = await _factory.LoginAsync(SeedData.VuViewer);

        await viewer.DeleteAsync($"/api/articles/{article.Id}");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"/api/articles/{article.Id}")).StatusCode);
    }

    [Theory]
    [InlineData(SeedData.VuViewer, HttpStatusCode.Forbidden)]
    [InlineData(SeedData.VuAdmin, HttpStatusCode.OK)]
    public async Task RefreshNews_DependsOnRole(string username, HttpStatusCode expectedStatus)
    {
        var client = await _factory.LoginAsync(username);

        var response = await client.PostAsync($"/api/companies/{AppleId}/articles/refresh", null);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData(SeedData.VuViewer, HttpStatusCode.Forbidden)]
    [InlineData(SeedData.VuAdmin, HttpStatusCode.NoContent)]
    public async Task FollowCompany_DependsOnRole(string username, HttpStatusCode expectedStatus)
    {
        var client = await _factory.LoginAsync(username);

        var response = await client.PutAsync($"/api/companies/{AmdId}/follow", null);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData(SeedData.VuViewer, HttpStatusCode.Forbidden)]
    [InlineData(SeedData.VuAdmin, HttpStatusCode.NoContent)]
    public async Task UnfollowCompany_DependsOnRole(string username, HttpStatusCode expectedStatus)
    {
        var client = await _factory.LoginAsync(username);

        var response = await client.DeleteAsync($"/api/companies/{AppleId}/follow");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    public void Dispose() => _factory.Dispose();
}
