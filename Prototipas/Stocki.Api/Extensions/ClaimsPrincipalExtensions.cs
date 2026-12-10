using System.Security.Claims;
using Stocki.Core.Models;

namespace Stocki.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public const string OrganizationIdClaim = "organization_id";

    public static int GetUserId(this ClaimsPrincipal principal) =>
        int.Parse(GetRequiredClaim(principal, ClaimTypes.NameIdentifier));

    public static int GetOrganizationId(this ClaimsPrincipal principal) =>
        int.Parse(GetRequiredClaim(principal, OrganizationIdClaim));

    public static UserRole GetRole(this ClaimsPrincipal principal) =>
        Enum.Parse<UserRole>(GetRequiredClaim(principal, ClaimTypes.Role));

    private static string GetRequiredClaim(ClaimsPrincipal principal, string claimType) =>
        principal.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"The user has no '{claimType}' claim.");
}
