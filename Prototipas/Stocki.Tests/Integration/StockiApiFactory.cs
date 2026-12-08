using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;
using Stocki.Services.Data;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Integration;

/// <summary>
/// Paleidžia tikrą Stocki API atmintyje (WebApplicationFactory). Duomenų bazė – laikinas SQLite failas,
/// o išoriniai servisai (NewsAPI ir Gemini) pakeisti fake'ais, kad testai būtų pakartojami.
/// </summary>
internal sealed class StockiApiFactory : WebApplicationFactory<Program>
{
    public const string ValidAnalysisJson =
        """{"summary": "Apple pristatė naują produktą.", "sentiment": "Positive", "importance": 8}""";

    private readonly string _dataDirectory;
    private readonly bool _ownsDataDirectory;

    /// <param name="dataDirectory">
    /// Katalogas DB failui ir Data Protection raktams. Perdavus tą patį katalogą dviem fabrikams,
    /// jie veikia kaip du to paties serverio procesai su bendra DB ir raktais.
    /// </param>
    public StockiApiFactory(string? dataDirectory = null)
    {
        _ownsDataDirectory = dataDirectory is null;
        _dataDirectory = dataDirectory ?? CreateTemporaryDirectory();
    }

    public FakeNewsSource NewsSource { get; } = new();

    // Galima pakeisti teste (pvz. į visada blogą JSON grąžinantį klientą)
    public ILanguageModelClient LanguageModel { get; set; } =
        new FakeLanguageModelClient(FakeLanguageModelClient.Returns(ValidAnalysisJson));

    public static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "stocki-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    public static void DeleteDirectory(string path)
    {
        // SQLite laiko failą atidarytą ryšių telkinyje, todėl pirmiausia jį išvalome
        SqliteConnection.ClearAllPools();

        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
            // Laikinų failų nepavykus ištrinti testas vis tiek laikomas sėkmingu
        }
    }

    /// <summary>
    /// Sukuria HTTP klientą ir prisijungia nurodytu seed vartotoju (slapukas saugomas kliente).
    /// </summary>
    public async Task<HttpClient> LoginAsync(string username)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { username, password = SeedData.DemoPassword });
        response.EnsureSuccessStatusCode();
        return client;
    }

    public async Task<Article> AddArticleAsync(int organizationId, int companyId, string url, int importance = 5)
    {
        var article = new Article
        {
            OrganizationId = organizationId,
            CompanyId = companyId,
            Title = $"Naujiena {url}",
            Url = url,
            SourceName = "Testas",
            PublishedAt = DateTime.UtcNow.AddHours(-importance),
            Summary = "Santrauka.",
            Sentiment = Sentiment.Neutral,
            ImportanceScore = importance,
            AnalyzedAt = DateTime.UtcNow
        };

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Articles.Add(article);
        await dbContext.SaveChangesAsync();

        return article;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Stocki", $"Data Source={Path.Combine(_dataDirectory, "stocki.db")}");
        builder.UseSetting("DataProtection:KeysPath", Path.Combine(_dataDirectory, "keys"));
        builder.UseSetting("NewsApi:UseSampleData", "true");
        builder.UseSetting("Gemini:ApiKey", "test-key");
        builder.UseSetting("UseHttpsRedirection", "false");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<INewsSource>(_ => NewsSource);
            services.AddTransient(_ => LanguageModel);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _ownsDataDirectory)
        {
            DeleteDirectory(_dataDirectory);
        }
    }
}
