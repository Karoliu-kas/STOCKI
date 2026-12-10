using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.Auth;

public sealed class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsernameAsync(username.Trim(), cancellationToken);

        return user is not null && _passwordHasher.Verify(user.PasswordHash, password)
            ? user
            : null;
    }
}
