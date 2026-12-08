namespace Stocki.Core.Models;

/// <summary>
/// Klientas (organizacija). Visi jos naudotojai mato tas pačias sekamas įmones ir naujienas.
/// </summary>
public class Organization
{
    public const int DefaultMinImportanceScore = NewsAnalysis.MinImportanceScore;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Kliento nustatymas: rodomos tik naujienos, kurių svarbos balas ne mažesnis už šį (1–10)
    public int MinImportanceScore { get; set; } = DefaultMinImportanceScore;

    public List<User> Users { get; set; } = [];
    public List<OrganizationCompany> FollowedCompanies { get; set; } = [];
}
