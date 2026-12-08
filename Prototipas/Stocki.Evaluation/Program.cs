using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Stocki.Core.Analysis;
using Stocki.Core.Models;
using Stocki.Evaluation;
using Stocki.Services;

// AI kokybės vertinimas: realus Gemini atsakymas lyginamas su žmogaus nustatytu tonu.
// Paleidimas (iš Prototipas katalogo):  dotnet run --project Stocki.Evaluation -- evaluation/articles.json
// Gemini raktas imamas iš to paties User Secrets kaip Stocki.Api arba iš aplinkos kintamojo Gemini__ApiKey.

Console.OutputEncoding = Encoding.UTF8;

var articlesPath = args.Length > 0 ? args[0] : Path.Combine("evaluation", "articles.json");
var resultsDirectory = args.Length > 1 ? args[1] : Path.Combine("evaluation", "results");

if (!File.Exists(articlesPath))
{
    Console.Error.WriteLine($"Nerastas failas {Path.GetFullPath(articlesPath)}. Paleiskite iš Prototipas katalogo.");
    return 1;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Configuration.AddUserSecrets<EvaluationRunner>(optional: true);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddGemini(builder.Configuration);
builder.Services.Configure<AnalysisOptions>(builder.Configuration.GetSection(AnalysisOptions.SectionName));
builder.Services.AddSingleton<NewsAnalyzer>();

using var host = builder.Build();

NewsAnalyzer analyzer;
try
{
    analyzer = host.Services.GetRequiredService<NewsAnalyzer>();
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine("Netinkama Gemini konfigūracija: " + string.Join(" ", ex.Failures));
    Console.Error.WriteLine("Nustatykite raktą: dotnet user-secrets set \"Gemini:ApiKey\" \"<raktas>\" --project Stocki.Api");
    return 1;
}

IReadOnlyList<EvaluationArticle> allArticles;
try
{
    allArticles = await ReadArticlesAsync(articlesPath);
}
catch (JsonException ex)
{
    Console.Error.WriteLine($"Failas {articlesPath} nėra tinkamas JSON: {ex.Message}");
    return 1;
}
var selected = SelectArticlesWithExpectedSentiment(allArticles);

if (selected.Count == 0)
{
    Console.Error.WriteLine($"Faile {articlesPath} nėra straipsnių su užpildytu expectedSentiment " +
        "(Positive, Neutral arba Negative). Užpildykite ir paleiskite iš naujo.");
    return 1;
}

Console.WriteLine($"Vertinama straipsnių: {selected.Count} (praleista be expectedSentiment: {allArticles.Count - selected.Count})");

var delay = builder.Configuration.GetValue("Evaluation:DelayBetweenArticles", TimeSpan.FromSeconds(6));
var runner = new EvaluationRunner(analyzer, delay);
var results = await runner.RunAsync(selected);

EvaluationReport.PrintTable(results);
EvaluationReport.PrintSummary(results);

Directory.CreateDirectory(resultsDirectory);
var csvPath = Path.Combine(resultsDirectory, $"ai-evaluation-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
await EvaluationReport.WriteCsvAsync(csvPath, results);
Console.WriteLine($"CSV: {Path.GetFullPath(csvPath)}");

return 0;

static async Task<IReadOnlyList<EvaluationArticle>> ReadArticlesAsync(string path)
{
    await using var stream = File.OpenRead(path);
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    return await JsonSerializer.DeserializeAsync<List<EvaluationArticle>>(stream, options) ?? [];
}

// Įrašai su tuščiu arba netinkamu expectedSentiment praleidžiami
static List<(EvaluationArticle Article, Sentiment Expected)> SelectArticlesWithExpectedSentiment(
    IReadOnlyList<EvaluationArticle> articles)
{
    var selected = new List<(EvaluationArticle, Sentiment)>();

    foreach (var article in articles)
    {
        if (string.IsNullOrWhiteSpace(article.ExpectedSentiment))
        {
            continue;
        }

        if (Enum.TryParse<Sentiment>(article.ExpectedSentiment, ignoreCase: true, out var expected)
            && Enum.IsDefined(expected))
        {
            selected.Add((article, expected));
        }
        else
        {
            Console.WriteLine($"Praleista (netinkamas expectedSentiment \"{article.ExpectedSentiment}\"): {article.Title}");
        }
    }

    return selected;
}
