using System.Text.Json.Serialization;

namespace Stocki.Services.Gemini;

internal sealed record GeminiRequest(List<GeminiContent> Contents, GeminiGenerationConfig GenerationConfig);

internal sealed record GeminiGenerationConfig(
    string ResponseMimeType,
    GeminiSchema ResponseSchema,
    double Temperature,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiThinkingConfig? ThinkingConfig = null);

internal sealed record GeminiThinkingConfig(string ThinkingLevel);

internal sealed record GeminiSchema(
    string Type,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, GeminiSchema>? Properties = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<string>? Required = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<string>? Enum = null);

internal sealed record GeminiResponse(List<GeminiCandidate>? Candidates);

internal sealed record GeminiCandidate(GeminiContent? Content);

internal sealed record GeminiContent(List<GeminiPart>? Parts);

internal sealed record GeminiPart(string? Text);
