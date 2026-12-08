namespace Stocki.Core.Models;

/// <summary>
/// Bendras įmonių katalogas – vienodas visoms organizacijoms.
/// Kurias įmones seka organizacija, saugoma <see cref="OrganizationCompany"/>.
/// </summary>
public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;        // "Apple"
    public string Ticker { get; set; } = string.Empty;      // "AAPL"
    public string SearchQuery { get; set; } = string.Empty; // užklausa, siunčiama į NewsAPI

    public List<Company> Competitors { get; set; } = [];
    public List<Article> Articles { get; set; } = [];
}
