using Microsoft.Extensions.Diagnostics.HealthChecks;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.HealthChecks;

public sealed class DatabaseHealthCheck(WorkoutTrackerDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Database connection is unavailable.");
    }
}