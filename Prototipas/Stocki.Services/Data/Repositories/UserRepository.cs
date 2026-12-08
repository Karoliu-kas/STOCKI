using Microsoft.EntityFrameworkCore;
using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Repositories;

internal sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _dbContext;

    public UserRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .Include(user => user.Organization)
            .SingleOrDefaultAsync(user => user.Username == username, cancellationToken);
}
