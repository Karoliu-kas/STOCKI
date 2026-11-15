using Microsoft.AspNetCore.Identity;
using Stocki.Core.Models;
using IPasswordHasher = Stocki.Core.Interfaces.IPasswordHasher;

namespace Stocki.Services.Auth;

/// <summary>
/// Naudoja ASP.NET Core Identity slaptažodžių maišos algoritmą (PBKDF2 su druska).
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    // Identity algoritmas vartotojo objekto nenaudoja, todėl perduodamas tuščias
    private static readonly User UnusedUser = new();

    public string Hash(string password) => _hasher.HashPassword(UnusedUser, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(UnusedUser, passwordHash, password) != PasswordVerificationResult.Failed;
}
