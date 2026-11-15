using Microsoft.EntityFrameworkCore;
using Stocki.Services.Data;

namespace Stocki.Api.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>
    /// Sukuria duomenų bazę (jei jos nėra) ir pritaiko naujausias migracijas.
    /// </summary>
    public static void ApplyDatabaseMigrations(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Database.Migrate();
    }
}
