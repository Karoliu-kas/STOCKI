using System.Text.Json.Serialization;

namespace Stocki.Services.Gemini;

// Gemini generateContent užklausos ir atsakymo struktūra:
// https://ai.google.dev/api/generate-content

internal sealed record GeminiRequest(List<GeminiContent> Contents, GeminiGenerationConfig GenerationConfig);

/// <param name="ResponseSchema">JSON schema, kurios modelis privalo laikytis (struktūrizuotas atsakymas).</param>
/// <param name="Temperature">0 – kuo mažiau atsitiktinumo, tas pats straipsnis analizuojamas vienodai.</param>
/// <param name="ThinkingConfig">Nenurodžius (null) naudojamas modelio numatytasis lygis.</param>
internal sealed record GeminiGenerationConfig(
    string ResponseMimeType,
    GeminiSchema ResponseSchema,
    double Temperature,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiThinkingConfig? ThinkingConfig = null);

/// <param name="ThinkingLevel">Gemini 3 "mąstymo" lygis (minimal, low, medium, high). Žemesnis – greitesnis atsakymas.</param>
internal sealed record GeminiThinkingConfig(string ThinkingLevel);

/// <summary>
/// Gemini schemos (OpenAPI poaibio) objektas: https://ai.google.dev/api/caching#Schema
/// Nenurodyti (null) laukai į JSON neįrašomi.
/// </summary>
internal sealed record GeminiSchema(
    string Type,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, GeminiSchema>? Properties = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<string>? Required = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<string>? Enum = null);

internal sealed record GeminiResponse(List<GeminiCandidate>? Candidates);

internal sealed record GeminiCandidate(GeminiContent? Content);

internal sealed record GeminiContent(List<GeminiPart>? Parts);

internal sealed record GeminiPart(string? Text);
