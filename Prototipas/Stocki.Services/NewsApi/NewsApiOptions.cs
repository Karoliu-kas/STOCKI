using System.ComponentModel.DataAnnotations;

namespace Stocki.Services.NewsApi;

public sealed class NewsApiOptions : IValidatableObject
{
    public const string SectionName = "NewsApi";

    /// <summary>
    /// Atsarginis režimas: vietoj NewsAPI naudojamos pavyzdinės naujienos
    /// (kai pasiektas užklausų limitas arba nėra interneto ryšio).
    /// </summary>
    public bool UseSampleData { get; set; }

    [Required]
    public string BaseUrl { get; set; } = "https://newsapi.org/v2/";

    public string ApiKey { get; set; } = string.Empty;

    public string Language { get; set; } = "en";

    public string SearchIn { get; set; } = "title,description";

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!UseSampleData && string.IsNullOrWhiteSpace(ApiKey))
        {
            yield return new ValidationResult(
                "NewsApi:ApiKey is not configured. Set it with 'dotnet user-secrets' or enable NewsApi:UseSampleData.",
                [nameof(ApiKey)]);
        }
    }
}
