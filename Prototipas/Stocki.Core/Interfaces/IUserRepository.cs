using Stocki.Core.Models;

namespace Stocki.Core.Interfaces;

public interface IUserRepository
{
    /// <summary>
    /// Grąžina vartotoją kartu su jo organizacija, arba null, jei tokio nėra.
    /// </summary>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
}
