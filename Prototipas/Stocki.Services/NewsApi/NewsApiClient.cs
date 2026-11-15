using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.NewsApi;

internal sealed class NewsApiClient(HttpClient httpClient, IOptions<NewsApiOptions> options) : INewsSource
{
    private const string RemovedArticleMarker = "[Removed]";

    private readonly NewsApiOptions _options = options.Value;

    public async Task<IReadOnlyList<NewsItem>> GetLatestAsync(
        string query,
        DateTime? publishedAfter,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(BuildRequestUri(query, publishedAfter), cancellationToken);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new NewsSourceException(NewsSourceError.RateLimited, "NewsAPI request limit reached");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new NewsSourceException(
                NewsSourceError.Unavailable, $"NewsAPI returned status code {(int)response.StatusCode}");
        }

        var body = await ReadBodyAsync(response, cancellationToken);

        if (body.Status != "ok")
        {
            throw new NewsSourceException(NewsSourceError.Unavailable, $"NewsAPI returned an error: {body.Message}");
        }

        return (body.Articles ?? [])
            .Select(ToNewsItem)
            .OfType<NewsItem>()
            .ToList();
    }

    private string BuildRequestUri(string query, DateTime? publishedAfter)
    {
        var parameters = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"searchIn={_options.SearchIn}",
            $"language={_options.Language}",
            "sortBy=publishedAt",
            $"pageSize={_options.PageSize}"
        };

        if (publishedAfter is { } from)
        {
            parameters.Add($"from={from.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)}");
        }

        return "everything?" + string.Join('&', parameters);
    }

    private async Task<HttpResponseMessage> SendAsync(string requestUri, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.GetAsync(requestUri, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new NewsSourceException(NewsSourceError.Unavailable, "NewsAPI is unreachable", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NewsSourceException(NewsSourceError.Unavailable, "NewsAPI request timed out", ex);
        }
    }

    private static async Task<NewsApiResponse> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<NewsApiResponse>(cancellationToken)
                ?? throw new NewsSourceException(NewsSourceError.Unavailable, "NewsAPI returned an empty response");
        }
        catch (JsonException ex)
        {
            throw new NewsSourceException(NewsSourceError.Unavailable, "NewsAPI returned invalid JSON", ex);
        }
    }

    // Grąžina null straipsniams, kuriuose trūksta privalomų duomenų arba kurie pašalinti iš šaltinio
    private static NewsItem? ToNewsItem(NewsApiArticle article)
    {
        if (string.IsNullOrWhiteSpace(article.Title)
            || string.IsNullOrWhiteSpace(article.Url)
            || article.PublishedAt is null
            || article.Title == RemovedArticleMarker)
        {
            return null;
        }

        return new NewsItem(
            Title: WebUtility.HtmlDecode(article.Title.Trim()),
            Description: NewsTextCleaner.Clean(article.Description),
            Content: NewsTextCleaner.Clean(article.Content),
            Url: WebUtility.HtmlDecode(article.Url),
            SourceName: article.Source?.Name,
            PublishedAt: article.PublishedAt.Value.ToUniversalTime());
    }
}
