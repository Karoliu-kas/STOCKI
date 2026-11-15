using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Stocki.Core.Analysis;
using Stocki.Core.Exceptions;
using Stocki.Core.Models;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Core;

public sealed class NewsAnalyzerTests
{
    private const string ValidResponse = """{"summary": "Apple pristatė naują produktą.", "sentiment": "Positive", "importance": 8}""";
    private const string InvalidResponse = """{"summary": "Trūksta laukų."}""";

    private static readonly NewsItem Item = new(
        "Apple launches new product", "Description", "Content", "https://news.com/apple", "Reuters", DateTime.UtcNow);

    private static NewsAnalyzer CreateAnalyzer(FakeLanguageModelClient client) =>
        new(client, Options.Create(new AnalysisOptions { MaxAttempts = 3 }), NullLogger<NewsAnalyzer>.Instance);

    [Fact]
    public async Task AnalyzeAsync_ValidResponse_ReturnsAnalysisAfterOneAttempt()
    {
        var client = new FakeLanguageModelClient(FakeLanguageModelClient.Returns(ValidResponse));

        var analysis = await CreateAnalyzer(client).AnalyzeAsync(Item, "Apple");

        Assert.Equal(new NewsAnalysis("Apple pristatė naują produktą.", Sentiment.Positive, 8), analysis);
        Assert.Equal(1, client.CallCount);
    }

    [Fact]
    public async Task AnalyzeAsync_InvalidThenValidResponse_RetriesAndReturnsAnalysis()
    {
        var client = new FakeLanguageModelClient(
            FakeLanguageModelClient.Returns(InvalidResponse),
            FakeLanguageModelClient.Returns(ValidResponse));

        var analysis = await CreateAnalyzer(client).AnalyzeAsync(Item, "Apple");

        Assert.NotNull(analysis);
        Assert.Equal(2, client.CallCount);
    }

    [Fact]
    public async Task AnalyzeAsync_AlwaysInvalidResponse_ReturnsNullAfterThreeAttempts()
    {
        var client = new FakeLanguageModelClient(FakeLanguageModelClient.Returns(InvalidResponse));

        var analysis = await CreateAnalyzer(client).AnalyzeAsync(Item, "Apple");

        Assert.Null(analysis);
        Assert.Equal(3, client.CallCount);
    }

    [Fact]
    public async Task AnalyzeAsync_ServiceErrorThenValidResponse_RetriesWithoutThrowing()
    {
        var client = new FakeLanguageModelClient(
            FakeLanguageModelClient.Throws(new LanguageModelException("Service unavailable")),
            FakeLanguageModelClient.Returns(ValidResponse));

        var analysis = await CreateAnalyzer(client).AnalyzeAsync(Item, "Apple");

        Assert.NotNull(analysis);
        Assert.Equal(2, client.CallCount);
    }

    [Fact]
    public async Task AnalyzeAsync_ServiceAlwaysUnavailable_ReturnsNull()
    {
        var client = new FakeLanguageModelClient(
            FakeLanguageModelClient.Throws(new LanguageModelException("Service unavailable")));

        var analysis = await CreateAnalyzer(client).AnalyzeAsync(Item, "Apple");

        Assert.Null(analysis);
        Assert.Equal(3, client.CallCount);
    }
}
