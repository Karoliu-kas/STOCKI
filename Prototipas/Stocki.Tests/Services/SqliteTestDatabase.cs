using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Stocki.Services.Data;

namespace Stocki.Tests.Services;

/// <summary>
/// Tikra SQLite duomenų bazė atmintyje (be failo) su seed duomenimis (organizacijos, vartotojai, įmonės).
/// </summary>
internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteTestDatabase()
    {
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        DbContext = new AppDbContext(options);
        DbContext.Database.EnsureCreated();
    }

    public AppDbContext DbContext { get; }

    public void Dispose()
    {
        DbContext.Dispose();
        _connection.Dispose();
    }
}
