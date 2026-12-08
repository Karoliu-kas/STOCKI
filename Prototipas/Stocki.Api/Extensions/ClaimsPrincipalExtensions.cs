using System.Security.Claims;
using Stocki.Core.Models;

namespace Stocki.Api.Extensions;

/// <summary>
/// Prisijungusio vartotojo duomenys imami TIK iš autentifikacijos slapuko (cookie) claims.
/// Slapukas pasirašytas ir užšifruotas Data Protection raktais, todėl naršyklė jo pakeisti negali.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public const string OrganizationIdClaim = "organization_id";

    public static int GetUserId(this ClaimsPrincipal principal) =>
        int.Parse(GetRequiredClaim(principal, ClaimTypes.NameIdentifier));

    /// <summary>
    /// Organizacija, kurios duomenis vartotojas gali matyti. NIEKADA neimama iš užklausos parametrų.
    /// </summary>
    public static int GetOrganizationId(this ClaimsPrincipal principal) =>
        int.Parse(GetRequiredClaim(principal, OrganizationIdClaim));

    public static UserRole GetRole(this ClaimsPrincipal principal) =>
        Enum.Parse<UserRole>(GetRequiredClaim(principal, ClaimTypes.Role));

    private static string GetRequiredClaim(ClaimsPrincipal principal, string claimType) =>
        principal.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"The user has no '{claimType}' claim.");
}
