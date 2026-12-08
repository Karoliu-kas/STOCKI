namespace Stocki.Core.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    // Kuriai organizacijai priklauso vartotojas ir kokia jo rolė joje
    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    public UserRole Role { get; set; } = UserRole.Viewer;
}
