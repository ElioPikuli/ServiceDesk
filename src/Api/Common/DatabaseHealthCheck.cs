using Microsoft.Extensions.Diagnostics.HealthChecks;
using ServiceDesk.Api.Data;

namespace ServiceDesk.Api.Common;

/// <summary>Reports the app as unhealthy when it cannot reach PostgreSQL.</summary>
public class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to the database.");
    }
}
