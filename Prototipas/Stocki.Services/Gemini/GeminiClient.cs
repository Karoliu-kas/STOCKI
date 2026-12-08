using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Core.Interfaces;

namespace Stocki.Services.Gemini;

internal sealed class GeminiClient(HttpClient httpClient, IOptions<GeminiOptions> options) : ILanguageModelClient
{
    private const string JsonMimeType = "application/json";

    private readonly string _requestUri = $"models/{options.Value.Model}:generateContent";
    private readonly double _temperature = options.Value.Temperature;
    private readonly GeminiThinkingConfig? _thinkingConfig = string.IsNullOrWhiteSpace(options.Value.ThinkingLevel)
        ? null
        : new GeminiThinkingConfig(options.Value.ThinkingLevel);

    public async Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new GeminiRequest(
            Contents: [new GeminiContent([new GeminiPart(prompt)])],
            GenerationConfig: new GeminiGenerationConfig(
                JsonMimeType, AnalysisResponseSchema.Instance, _temperature, _thinkingConfig));

        using var response = await SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new LanguageModelException($"Gemini returned status code {(int)response.StatusCode}");
        }

        var body = await ReadBodyAsync(response, cancellationToken);
        var text = ExtractText(body);

        return string.IsNullOrWhiteSpace(text)
            ? throw new LanguageModelException("Gemini returned an empty response")
            : text;
    }

    private async Task<HttpResponseMessage> SendAsync(GeminiRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.PostAsJsonAsync(_requestUri, request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LanguageModelException("Gemini is unreachable", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LanguageModelException("Gemini request timed out", ex);
        }
    }

    private static async Task<GeminiResponse?> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new LanguageModelException("Gemini returned invalid JSON", ex);
        }
    }

    private static string? ExtractText(GeminiResponse? body)
    {
        var parts = body?.Candidates?.FirstOrDefault()?.Content?.Parts;

        return parts is null ? null : string.Concat(parts.Select(part => part.Text));
    }
}
