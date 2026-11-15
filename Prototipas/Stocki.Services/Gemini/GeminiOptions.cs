using System.ComponentModel.DataAnnotations;

namespace Stocki.Services.Gemini;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    [Required]
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    [Required(ErrorMessage = "Gemini:ApiKey is not configured. Set it with 'dotnet user-secrets'.")]
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public string Model { get; set; } = string.Empty;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
