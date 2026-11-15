namespace Stocki.Services.Gemini;

// Gemini generateContent užklausos ir atsakymo struktūra:
// https://ai.google.dev/api/generate-content

internal sealed record GeminiRequest(List<GeminiContent> Contents, GeminiGenerationConfig GenerationConfig);

internal sealed record GeminiGenerationConfig(string ResponseMimeType);

internal sealed record GeminiResponse(List<GeminiCandidate>? Candidates);

internal sealed record GeminiCandidate(GeminiContent? Content);

internal sealed record GeminiContent(List<GeminiPart>? Parts);

internal sealed record GeminiPart(string? Text);
