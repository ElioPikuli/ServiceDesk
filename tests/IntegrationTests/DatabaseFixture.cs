using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data;

namespace ServiceDesk.IntegrationTests;

/// <summary>A PostgreSQL container with the real migrations applied.</summary>
public class DatabaseFixture : PostgresFixture, IAsyncLifetime
{
    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

    async Task IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }
}
