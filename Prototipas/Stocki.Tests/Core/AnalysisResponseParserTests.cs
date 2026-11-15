using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Tests.Core;

public sealed class AnalysisResponseParserTests
{
    [Fact]
    public void TryParse_ValidResponse_ReturnsAnalysis()
    {
        const string json = """{"summary": "  Santrauka.  ", "sentiment": "Negative", "importance": 3}""";

        var parsed = AnalysisResponseParser.TryParse(json, out var analysis);

        Assert.True(parsed);
        Assert.Equal(new NewsAnalysis("Santrauka.", Sentiment.Negative, 3), analysis);
    }

    [Theory]
    [InlineData("positive")]
    [InlineData("NEUTRAL")]
    public void TryParse_SentimentInDifferentCase_IsAccepted(string sentiment)
    {
        var json = $$"""{"summary": "Santrauka.", "sentiment": "{{sentiment}}", "importance": 5}""";

        Assert.True(AnalysisResponseParser.TryParse(json, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""["summary", "sentiment", "importance"]""")]
    [InlineData("""{"sentiment": "Positive", "importance": 5}""")]
    [InlineData("""{"summary": "", "sentiment": "Positive", "importance": 5}""")]
    [InlineData("""{"summary": "Santrauka.", "importance": 5}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Happy", "importance": 5}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "1", "importance": 5}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Positive"}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Positive", "importance": "5"}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Positive", "importance": 0}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Positive", "importance": 11}""")]
    [InlineData("""{"summary": "Santrauka.", "sentiment": "Positive", "importance": 5.5}""")]
    public void TryParse_InvalidResponse_IsRejected(string? json)
    {
        var parsed = AnalysisResponseParser.TryParse(json, out var analysis);

        Assert.False(parsed);
        Assert.Null(analysis);
    }
}
