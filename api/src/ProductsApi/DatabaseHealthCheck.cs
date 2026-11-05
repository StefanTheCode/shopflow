using Microsoft.Extensions.Diagnostics.HealthChecks;
using ProductsApi.Data;

namespace ProductsApi;

// GET /health reports Unhealthy (503) when the API can't reach Postgres.
public class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        return await db.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy("Database reachable.")
            : HealthCheckResult.Unhealthy("Cannot connect to the database.");
    }
}
