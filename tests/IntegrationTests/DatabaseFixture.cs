using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data;

namespace ServiceDesk.IntegrationTests;

/// <summary>A PostgreSQL container with the real migrations applied.</summary>
public class DatabaseFixture : PostgresFixture, IAsyncLifetime
{
    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

    /// <summary>Waits until a request is stopped by a lock that the test is holding.</summary>
    public async Task WaitUntilARequestIsBlockedAsync()
    {
        await using var db = CreateContext();
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await db.Database.SqlQuery<int>(
                $"""SELECT count(*)::int AS "Value" FROM pg_locks WHERE NOT granted""").SingleAsync() > 0)
            {
                return;
            }
            await Task.Delay(50);
        }
        Assert.Fail("No request was blocked.");
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }
}
