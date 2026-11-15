namespace Stocki.Core.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    // Įmonės, kurias vartotojas seka (ryšys daug su daug)
    public List<Company> FollowedCompanies { get; set; } = [];
}
