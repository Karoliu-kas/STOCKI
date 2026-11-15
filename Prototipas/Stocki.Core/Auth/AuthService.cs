using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Core.Auth;

public sealed class AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher)
{
    /// <summary>
    /// Sukuria naują vartotoją. Grąžina null, jei toks vartotojo vardas jau užimtas.
    /// </summary>
    public async Task<User?> RegisterAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        username = username.Trim();

        if (await userRepository.ExistsAsync(username, cancellationToken))
        {
            return null;
        }

        var user = new User
        {
            Username = username,
            PasswordHash = passwordHasher.Hash(password)
        };

        await userRepository.AddAsync(user, cancellationToken);
        return user;
    }

    /// <summary>
    /// Grąžina vartotoją, jei vardas ir slaptažodis teisingi, kitaip – null.
    /// </summary>
    public async Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByUsernameAsync(username.Trim(), cancellationToken);

        return user is not null && passwordHasher.Verify(user.PasswordHash, password)
            ? user
            : null;
    }
}
