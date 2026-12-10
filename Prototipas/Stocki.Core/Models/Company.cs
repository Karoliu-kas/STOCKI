namespace Stocki.Core.Models;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Ticker { get; set; } = string.Empty;
    public string SearchQuery { get; set; } = string.Empty;

    public List<Company> Competitors { get; set; } = [];
    public List<Article> Articles { get; set; } = [];
}
