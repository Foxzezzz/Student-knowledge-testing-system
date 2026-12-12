using KnowledgeTesting.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KnowledgeTesting.Api.Services;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext db;

    public DatabaseHealthCheck(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("PostgreSQL доступен")
                : HealthCheckResult.Unhealthy("PostgreSQL недоступен");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("PostgreSQL недоступен", exception);
        }
    }
}
