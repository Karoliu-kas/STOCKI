using Stocki.Core.Auth;
using Stocki.Services.Auth;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Core;

public sealed class AuthServiceTests
{
    private readonly InMemoryUserRepository _userRepository = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _authService = new AuthService(_userRepository, new IdentityPasswordHasher());
    }

    [Fact]
    public async Task RegisterAsync_NewUsername_CreatesUserWithHashedPassword()
    {
        var user = await _authService.RegisterAsync(" jonas ", "slaptazodis");

        Assert.NotNull(user);
        Assert.Equal("jonas", user.Username);
        Assert.NotEqual("slaptazodis", user.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_TakenUsername_ReturnsNull()
    {
        await _authService.RegisterAsync("jonas", "slaptazodis");

        var duplicate = await _authService.RegisterAsync("Jonas", "kitas-slaptazodis");

        Assert.Null(duplicate);
        Assert.Single(_userRepository.Users);
    }

    [Fact]
    public async Task AuthenticateAsync_CorrectPassword_ReturnsUser()
    {
        await _authService.RegisterAsync("jonas", "slaptazodis");

        var user = await _authService.AuthenticateAsync("jonas", "slaptazodis");

        Assert.NotNull(user);
    }

    [Fact]
    public async Task AuthenticateAsync_WrongPassword_ReturnsNull()
    {
        await _authService.RegisterAsync("jonas", "slaptazodis");

        var user = await _authService.AuthenticateAsync("jonas", "neteisingas");

        Assert.Null(user);
    }

    [Fact]
    public async Task AuthenticateAsync_UnknownUser_ReturnsNull()
    {
        var user = await _authService.AuthenticateAsync("nera", "slaptazodis");

        Assert.Null(user);
    }
}
