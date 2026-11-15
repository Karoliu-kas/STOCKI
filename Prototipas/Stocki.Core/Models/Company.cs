namespace Stocki.Core.Models;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;        // "Apple"
    public string Ticker { get; set; } = string.Empty;      // "AAPL"
    public string SearchQuery { get; set; } = string.Empty; // užklausa, siunčiama į NewsAPI

    // Kada paskutinį kartą sėkmingai atnaujintos naujienos (null – dar niekada)
    public DateTime? LastFetchedAt { get; set; }

    public List<Company> Competitors { get; set; } = [];
    public List<User> Followers { get; set; } = [];
    public List<Article> Articles { get; set; } = [];
}
