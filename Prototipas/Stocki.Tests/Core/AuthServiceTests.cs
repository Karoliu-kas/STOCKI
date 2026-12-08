using Stocki.Core.Auth;
using Stocki.Core.Models;
using Stocki.Services.Auth;
using Stocki.Services.Data;
using Stocki.Tests.Fakes;

namespace Stocki.Tests.Core;

public sealed class AuthServiceTests
{
    private readonly InMemoryUserRepository _userRepository = new();
    private readonly IdentityPasswordHasher _passwordHasher = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _authService = new AuthService(_userRepository, _passwordHasher);
        _userRepository.Users.Add(new User
        {
            Id = 1,
            Username = "jonas",
            PasswordHash = _passwordHasher.Hash("slaptazodis"),
            OrganizationId = 1,
            Role = UserRole.Admin
        });
    }

    [Fact]
    public async Task AuthenticateAsync_CorrectPassword_ReturnsUserWithOrganizationAndRole()
    {
        var user = await _authService.AuthenticateAsync(" Jonas ", "slaptazodis");

        Assert.NotNull(user);
        Assert.Equal(1, user.OrganizationId);
        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Fact]
    public async Task AuthenticateAsync_WrongPassword_ReturnsNull()
    {
        var user = await _authService.AuthenticateAsync("jonas", "neteisingas");

        Assert.Null(user);
    }

    [Fact]
    public async Task AuthenticateAsync_UnknownUser_ReturnsNull()
    {
        var user = await _authService.AuthenticateAsync("nera", "slaptazodis");

        Assert.Null(user);
    }

    [Theory]
    [InlineData(SeedData.VuAdmin)]
    [InlineData(SeedData.VuViewer)]
    [InlineData(SeedData.KaunasAdmin)]
    [InlineData(SeedData.KaunasViewer)]
    public void SeedUsers_DemoPassword_MatchesStoredHash(string username)
    {
        var user = SeedData.Users.Single(seedUser => seedUser.Username == username);

        Assert.True(_passwordHasher.Verify(user.PasswordHash, SeedData.DemoPassword));
    }
}
