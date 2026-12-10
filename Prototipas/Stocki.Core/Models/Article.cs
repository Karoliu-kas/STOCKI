namespace Stocki.Core.Models;

public class Article
{
    public int Id { get; set; }

    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? SourceName { get; set; }
    public DateTime PublishedAt { get; set; }

    public string Summary { get; set; } = string.Empty;
    public Sentiment Sentiment { get; set; }
    public int ImportanceScore { get; set; }
    public DateTime AnalyzedAt { get; set; }
}
