namespace Stocki.Core.Models;

public class Article
{
    public int Id { get; set; }

    // Kuriai organizacijai priklauso naujiena (kiekviena organizacija turi savo naujienų rinkinį)
    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    // Apie kurią įmonę naujiena (ryšys vienas su daug)
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    // Duomenys iš NewsAPI
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Url { get; set; } = string.Empty;   // pagal jį tikrinsim dublikatus
    public string? SourceName { get; set; }
    public DateTime PublishedAt { get; set; }

    // AI analizės rezultatas
    public string Summary { get; set; } = string.Empty;
    public Sentiment Sentiment { get; set; }
    public int ImportanceScore { get; set; }          // pvz. 1–10
    public DateTime AnalyzedAt { get; set; }
}
