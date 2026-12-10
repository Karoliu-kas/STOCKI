namespace Stocki.Core.Models;

public class Organization
{
    public const int DefaultMinImportanceScore = NewsAnalysis.MinImportanceScore;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public int MinImportanceScore { get; set; } = DefaultMinImportanceScore;

    public List<User> Users { get; set; } = [];
    public List<OrganizationCompany> FollowedCompanies { get; set; } = [];
}
