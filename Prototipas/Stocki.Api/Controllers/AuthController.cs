using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Auth;
using Stocki.Core.Models;

namespace Stocki.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(AuthRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterAsync(request.Username, request.Password, cancellationToken);

        if (user is null)
        {
            return Problem("Toks vartotojo vardas jau užimtas.", statusCode: StatusCodes.Status409Conflict);
        }

        await SignInAsync(user);
        return new UserResponse(user.Id, user.Username);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(AuthRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.AuthenticateAsync(request.Username, request.Password, cancellationToken);

        if (user is null)
        {
            return Problem("Neteisingas vartotojo vardas arba slaptažodis.", statusCode: StatusCodes.Status401Unauthorized);
        }

        await SignInAsync(user);
        return new UserResponse(user.Id, user.Username);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<UserResponse> Me() =>
        new UserResponse(User.GetUserId(), User.Identity!.Name!);

    private Task SignInAsync(User user)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username)
        ];

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
