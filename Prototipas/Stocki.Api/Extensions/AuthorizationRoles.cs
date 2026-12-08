using Stocki.Core.Models;

namespace Stocki.Api.Extensions;

/// <summary>
/// Rolių pavadinimai [Authorize(Roles = ...)] atributams. Paimami iš UserRole enum,
/// todėl pervadinus rolę kompiliatorius parodys visas vietas.
/// </summary>
public static class AuthorizationRoles
{
    public const string Admin = nameof(UserRole.Admin);
}
