namespace Stocki.Core.Models;

public class OrganizationCompany
{
    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public DateTime? LastFetchedAt { get; set; }
}
