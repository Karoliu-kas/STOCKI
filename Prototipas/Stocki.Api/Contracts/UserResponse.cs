using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record UserResponse(
    int Id,
    string Username,
    UserRole Role,
    int OrganizationId,
    string OrganizationName);
