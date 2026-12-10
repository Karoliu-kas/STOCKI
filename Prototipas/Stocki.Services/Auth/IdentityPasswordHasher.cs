using Microsoft.AspNetCore.Identity;
using Stocki.Core.Models;
using IPasswordHasher = Stocki.Core.Interfaces.IPasswordHasher;

namespace Stocki.Services.Auth;

internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    private static readonly User UnusedUser = new();

    public string Hash(string password) => _hasher.HashPassword(UnusedUser, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(UnusedUser, passwordHash, password) != PasswordVerificationResult.Failed;
}
