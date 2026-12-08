using System.Net;
using Microsoft.Extensions.Options;
using Stocki.Core.Exceptions;
using Stocki.Services.Gemini;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Services;

public sealed class GeminiClientTests
{
    private const string BaseUrl = "https://gemini.test/v1beta/";

    private static GeminiClient CreateClient(FakeHttpMessageHandler handler) =>
        new(handler.CreateClient(BaseUrl), Options.Create(new GeminiOptions { ApiKey = "test-key", Model = "test-model" }));

    [Fact]
    public async Task GenerateJsonAsync_ValidResponse_ReturnsModelText()
    {
        const string body = """
            {"candidates": [{"content": {"parts": [{"text": "{\"summary\": \"S\"}"}]}}]}
            """;
        var handler = FakeHttpMessageHandler.RespondingWith(HttpStatusCode.OK, body);

        var text = await CreateClient(handler).GenerateJsonAsync("prompt");

        Assert.Equal("""{"summary": "S"}""", text);
    }

    [Fact]
    public async Task GenerateJsonAsync_SendsPromptToConfiguredModel()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(
            HttpStatusCode.OK, """{"candidates": [{"content": {"parts": [{"text": "{}"}]}}]}""");

        await CreateClient(handler).GenerateJsonAsync("Analyze this");

        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal($"{BaseUrl}models/test-model:generateContent", handler.LastRequest.RequestUri!.ToString());
        Assert.Contains("Analyze this", handler.LastRequestBody);
        Assert.Contains("\"responseMimeType\":\"application/json\"", handler.LastRequestBody);
    }

    [Fact]
    public async Task GenerateJsonAsync_SendsResponseSchemaAndTemperature()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(
            HttpStatusCode.OK, """{"candidates": [{"content": {"parts": [{"text": "{}"}]}}]}""");

        await CreateClient(handler).GenerateJsonAsync("Analyze this");

        using var body = System.Text.Json.JsonDocument.Parse(handler.LastRequestBody!);
        var config = body.RootElement.GetProperty("generationConfig");
        var schema = config.GetProperty("responseSchema");

        Assert.Equal(0, config.GetProperty("temperature").GetDouble());
        Assert.Equal("OBJECT", schema.GetProperty("type").GetString());
        Assert.Equal(
            ["summary", "sentiment", "importance"],
            schema.GetProperty("required").EnumerateArray().Select(field => field.GetString()));
        Assert.Equal(
            ["Negative", "Neutral", "Positive"],
            schema.GetProperty("properties").GetProperty("sentiment").GetProperty("enum").EnumerateArray().Select(value => value.GetString()));
        Assert.Equal("INTEGER", schema.GetProperty("properties").GetProperty("importance").GetProperty("type").GetString());
        Assert.Equal("minimal", config.GetProperty("thinkingConfig").GetProperty("thinkingLevel").GetString());
    }

    [Fact]
    public async Task GenerateJsonAsync_EmptyThinkingLevel_DoesNotSendThinkingConfig()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(
            HttpStatusCode.OK, """{"candidates": [{"content": {"parts": [{"text": "{}"}]}}]}""");
        var options = new GeminiOptions { ApiKey = "test-key", Model = "test-model", ThinkingLevel = "" };
        var client = new GeminiClient(handler.CreateClient(BaseUrl), Options.Create(options));

        await client.GenerateJsonAsync("Analyze this");

        Assert.DoesNotContain("thinkingConfig", handler.LastRequestBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.OK, """{"candidates": []}""")]
    [InlineData(HttpStatusCode.OK, """{"candidates": [{"content": {"parts": [{"text": "  "}]}}]}""")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task GenerateJsonAsync_ErrorOrEmptyResponse_ThrowsLanguageModelException(HttpStatusCode statusCode, string body)
    {
        var handler = FakeHttpMessageHandler.RespondingWith(statusCode, body);

        await Assert.ThrowsAsync<LanguageModelException>(() => CreateClient(handler).GenerateJsonAsync("prompt"));
    }

    [Fact]
    public async Task GenerateJsonAsync_ServiceUnreachable_ThrowsLanguageModelException()
    {
        var handler = FakeHttpMessageHandler.Throwing(new HttpRequestException("Connection refused"));

        await Assert.ThrowsAsync<LanguageModelException>(() => CreateClient(handler).GenerateJsonAsync("prompt"));
    }
}
