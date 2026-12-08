using System.Net;
using System.Net.Http.Json;
using Stocki.Api.Contracts;
using Stocki.Services.Data;

namespace Stocki.Tests.Integration;

/// <summary>
/// Kliento nustatymas MinImportanceScore: keičia tik Admin, reikšmė tikrinama, poveikis – tik savai organizacijai.
/// </summary>
public sealed class OrganizationSettingsTests : IDisposable
{
    private const int AppleId = 1;

    private readonly StockiApiFactory _factory = new();

    [Fact]
    public async Task GetSettings_Viewer_ReturnsOwnOrganizationSettings()
    {
        var viewer = await _factory.LoginAsync(SeedData.KaunasViewer);

        var settings = await viewer.GetFromJsonAsync<OrganizationSettingsResponse>("/api/organization/settings", JsonOptions.Default);

        Assert.Equal("Kauno investuotojai", settings!.OrganizationName);
        Assert.Equal(1, settings.MinImportanceScore);
    }

    [Theory]
    [InlineData(SeedData.VuViewer, HttpStatusCode.Forbidden)]
    [InlineData(SeedData.VuAdmin, HttpStatusCode.NoContent)]
    public async Task UpdateSettings_DependsOnRole(string username, HttpStatusCode expectedStatus)
    {
        var client = await _factory.LoginAsync(username);

        var response = await client.PutAsJsonAsync("/api/organization/settings", new { minImportanceScore = 6 });

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-3)]
    public async Task UpdateSettings_OutOfRange_Returns400WithLithuanianMessage(int value)
    {
        var admin = await _factory.LoginAsync(SeedData.VuAdmin);

        var response = await admin.PutAsJsonAsync("/api/organization/settings", new { minImportanceScore = value });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("nuo 1 iki 10", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UpdateSettings_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged()
    {
        // Tie patys duomenys abiem organizacijoms: svarba 2, 5 ir 8
        foreach (var importance in new[] { 2, 5, 8 })
        {
            await _factory.AddArticleAsync(SeedData.VuOrganizationId, AppleId, $"https://news.com/a/{importance}", importance);
            await _factory.AddArticleAsync(SeedData.KaunasOrganizationId, AppleId, $"https://news.com/b/{importance}", importance);
        }

        var adminA = await _factory.LoginAsync(SeedData.VuAdmin);
        var viewerB = await _factory.LoginAsync(SeedData.KaunasViewer);
        var path = $"/api/companies/{AppleId}/articles";

        var beforeA = await adminA.GetFromJsonAsync<List<ArticleResponse>>(path, JsonOptions.Default);
        var beforeB = await viewerB.GetFromJsonAsync<List<ArticleResponse>>(path, JsonOptions.Default);

        (await adminA.PutAsJsonAsync("/api/organization/settings", new { minImportanceScore = 6 })).EnsureSuccessStatusCode();

        var afterA = await adminA.GetFromJsonAsync<List<ArticleResponse>>(path, JsonOptions.Default);
        var afterB = await viewerB.GetFromJsonAsync<List<ArticleResponse>>(path, JsonOptions.Default);

        Assert.Equal(3, beforeA!.Count);
        Assert.Equal([8], afterA!.Select(article => article.ImportanceScore));
        Assert.Equal(beforeB!.Select(article => article.Id), afterB!.Select(article => article.Id));
        Assert.Equal(3, afterB.Count);
    }

    public void Dispose() => _factory.Dispose();
}
