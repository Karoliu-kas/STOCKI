using System.Net;
using System.Net.Http.Json;
using Stocki.Api.Contracts;
using Stocki.Services.Data;

namespace Stocki.Tests.Integration;

/// <summary>
/// Organizacijų izoliacija API lygiu: A organizacijos vartotojas nurodo TEISINGĄ B įrašo ID,
/// bet serveris organizaciją ima iš prisijungimo slapuko, todėl B duomenų negauna (404).
/// </summary>
public sealed class ApiIsolationTests : IDisposable
{
    private const int AppleId = 1;
    private const int TeslaId = 4; // seka tik B

    private readonly StockiApiFactory _factory = new();

    [Fact]
    public async Task GetArticleById_OtherOrganizationArticle_Returns404()
    {
        var articleOfB = await _factory.AddArticleAsync(SeedData.KaunasOrganizationId, AppleId, "https://news.com/b");
        var clientA = await _factory.LoginAsync(SeedData.VuViewer);

        var response = await clientA.GetAsync($"/api/articles/{articleOfB.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetArticleById_OwnOrganizationArticle_Returns200()
    {
        var articleOfA = await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/a");
        var clientA = await _factory.LoginAsync(SeedData.VuViewer);

        var article = await clientA.GetFromJsonAsync<ArticleResponse>($"/api/articles/{articleOfA.Id}", JsonOptions.Default);

        Assert.Equal("https://news.com/a", article!.Url);
    }

    [Fact]
    public async Task GetCompanyArticles_SameCompany_ReturnsOnlyOwnOrganizationArticles()
    {
        await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, "https://news.com/a");
        await _factory.AddArticleAsync(SeedData.KaunasOrganizationId, AppleId, "https://news.com/b");
        var clientA = await _factory.LoginAsync(SeedData.VuViewer);

        var articles = await clientA.GetFromJsonAsync<List<ArticleResponse>>($"/api/companies/{AppleId}/articles", JsonOptions.Default);

        Assert.Equal(["https://news.com/a"], articles!.Select(article => article.Url));
    }

    [Fact]
    public async Task Refresh_CompanyFollowedOnlyByOtherOrganization_Returns404()
    {
        var adminA = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await adminA.PostAsync($"/api/companies/{TeslaId}/articles/refresh", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Me_ReturnsOrganizationAndRoleFromLogin()
    {
        var clientB = await _factory.LoginAsync(SeedData.KaunasViewer);

        var me = await clientB.GetFromJsonAsync<UserResponse>("/api/auth/me", JsonOptions.Default);

        Assert.Equal(SeedData.KaunasOrganizationId, me!.OrganizationId);
        Assert.Equal("Kauno investuotojai", me.OrganizationName);
        Assert.Equal(Stocki.Core.Models.UserRole.Viewer, me.Role);
    }

    public void Dispose() => _factory.Dispose();
}
