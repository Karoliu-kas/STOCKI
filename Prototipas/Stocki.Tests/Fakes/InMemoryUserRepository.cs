using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.SingleOrDefault(user => IsSameUsername(user, username)));

    public Task<bool> ExistsAsync(string username, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Any(user => IsSameUsername(user, username)));

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        user.Id = Users.Count + 1;
        Users.Add(user);
        return Task.CompletedTask;
    }

    // Atkartoja duomenų bazės NOCASE palyginimą
    private static bool IsSameUsername(User user, string username) =>
        string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase);
}
