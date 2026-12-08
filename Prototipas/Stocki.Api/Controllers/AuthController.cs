using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Auth;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Api.Controllers;

/// <summary>
/// Prisijungimas. Vieša registracija išjungta – vartotojai priklauso iš anksto sukurtoms organizacijoms.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly IOrganizationRepository _organizationRepository;

    public AuthController(AuthService authService, IOrganizationRepository organizationRepository)
    {
        _authService = authService;
        _organizationRepository = organizationRepository;
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(AuthRequest request, CancellationToken cancellationToken)
    {
        var user = await _authService.AuthenticateAsync(request.Username, request.Password, cancellationToken);

        if (user is null)
        {
            return Problem("Neteisingas vartotojo vardas arba slaptažodis.", statusCode: StatusCodes.Status401Unauthorized);
        }

        await SignInAsync(user);
        return new UserResponse(user.Id, user.Username, user.Role, user.OrganizationId, user.Organization.Name);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>
    /// Prisijungusio vartotojo informacija: frontas pagal rolę slepia Admin mygtukus.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        var organizationId = User.GetOrganizationId();
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        return new UserResponse(
            User.GetUserId(),
            User.Identity!.Name!,
            User.GetRole(),
            organizationId,
            organization?.Name ?? string.Empty);
    }

    // Organizacija ir rolė įrašomos į slapuką prisijungimo metu. Vėliau serveris jas ima iš čia,
    // todėl nereikia jokios sesijos serverio atmintyje.
    private Task SignInAsync(User user)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(ClaimsPrincipalExtensions.OrganizationIdClaim, user.OrganizationId.ToString())
        ];

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
