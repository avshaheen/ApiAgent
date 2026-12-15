using ApiAgent.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ApiAgent.Application.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>
    /// Code-first: creates the database (if missing) and all tables
    /// by applying the EF Core migrations from ApiAgent.DataAccess/Migrations.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!dbContext.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No migrations found. In Package Manager Console run: Add-Migration InitialCreate " +
                "(Default project: ApiAgent.DataAccess, Startup project: ApiAgent.Application)");
        }

        await dbContext.Database.MigrateAsync();
    }
}
