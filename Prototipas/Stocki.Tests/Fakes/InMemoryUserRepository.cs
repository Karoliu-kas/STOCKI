using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.SingleOrDefault(user => IsSameUsername(user, username)));

    // Atkartoja duomenų bazės NOCASE palyginimą
    private static bool IsSameUsername(User user, string username) =>
        string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase);
}
