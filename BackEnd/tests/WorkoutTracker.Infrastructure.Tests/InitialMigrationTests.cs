using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class InitialMigrationTests
{
    [Fact]
    public async Task InitialMigration_CreatesIdentityAndRefreshTablesInIsolatedPostgres()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();

        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), postgresOptions =>
                postgresOptions.MigrationsAssembly(typeof(WorkoutTrackerDbContext).Assembly.FullName))
            .Options;

        await using var dbContext = new WorkoutTrackerDbContext(options);
        await dbContext.Database.MigrateAsync();

        Assert.Empty(await dbContext.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await dbContext.Users.CountAsync());
        Assert.Equal(0, await dbContext.RefreshSessions.CountAsync());
        Assert.Equal(0, await dbContext.RefreshTokens.CountAsync());
    }
}