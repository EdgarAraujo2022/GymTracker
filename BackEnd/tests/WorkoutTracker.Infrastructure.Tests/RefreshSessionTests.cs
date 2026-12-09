using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Infrastructure.Authentication;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class RefreshSessionTests
{
    [Fact]
    public async Task RotateAsync_StoresOnlyHashesAndRevokesSessionWhenOldTokenIsReused()
    {
        var fixture = await CreateFixtureAsync();
        await using var postgres = fixture.Postgres;
        await using var dbContext = fixture.DbContext;
        var service = fixture.CreateService();
        var userId = await AddConfirmedUserAsync(dbContext, fixture.Clock.UtcNow);
        var first = await service.CreateAsync(userId, "test-agent", "127.0.0.1", CancellationToken.None);

        var storedToken = await dbContext.RefreshTokens.SingleAsync();
        Assert.NotEqual(first.RefreshToken, storedToken.TokenHash);
        Assert.Equal(64, storedToken.TokenHash.Length);

        var rotated = await service.RotateAsync(first.RefreshToken, "test-agent", "127.0.0.1", CancellationToken.None);
        Assert.NotNull(rotated);
        Assert.NotEqual(first.RefreshToken, rotated.RefreshToken);

        var replay = await service.RotateAsync(first.RefreshToken, "test-agent", "127.0.0.1", CancellationToken.None);

        Assert.Null(replay);
        var session = await dbContext.RefreshSessions.SingleAsync();
        Assert.NotNull(session.RevokedAt);
    }

    [Fact]
    public async Task RotateAsync_RejectsAndRevokesIdleExpiredSession()
    {
        var fixture = await CreateFixtureAsync();
        await using var postgres = fixture.Postgres;
        await using var dbContext = fixture.DbContext;
        var service = fixture.CreateService();
        var userId = await AddConfirmedUserAsync(dbContext, fixture.Clock.UtcNow);
        var grant = await service.CreateAsync(userId, null, null, CancellationToken.None);
        fixture.Clock.Advance(TimeSpan.FromMinutes(121));

        var result = await service.RotateAsync(grant.RefreshToken, null, null, CancellationToken.None);

        Assert.Null(result);
        Assert.NotNull((await dbContext.RefreshSessions.SingleAsync()).RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_PreventsRefreshAfterLogout()
    {
        var fixture = await CreateFixtureAsync();
        await using var postgres = fixture.Postgres;
        await using var dbContext = fixture.DbContext;
        var service = fixture.CreateService();
        var userId = await AddConfirmedUserAsync(dbContext, fixture.Clock.UtcNow);
        var grant = await service.CreateAsync(userId, null, null, CancellationToken.None);

        await service.RevokeAsync(grant.RefreshToken, CancellationToken.None);
        var result = await service.RotateAsync(grant.RefreshToken, null, null, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task UnverifiedMode_AllowsActivityAndRotation_ThenRevokesWhenDisabled()
    {
        var fixture = await CreateFixtureAsync();
        await using var postgres = fixture.Postgres;
        await using var dbContext = fixture.DbContext;
        var userId = await AddConfirmedUserAsync(dbContext, fixture.Clock.UtcNow);
        var user = await dbContext.Users.SingleAsync(user => user.Id == userId);
        user.EmailConfirmed = false;
        await dbContext.SaveChangesAsync();
        var enabled = fixture.CreateService(allowUnverifiedEmail: true);
        var grant = await enabled.CreateAsync(userId, null, null, CancellationToken.None);

        Assert.True(await enabled.TouchAsync(grant.SessionId, CancellationToken.None));
        var rotated = await enabled.RotateAsync(grant.RefreshToken, null, null, CancellationToken.None);
        Assert.NotNull(rotated);

        var disabled = fixture.CreateService();
        Assert.False(await disabled.TouchAsync(grant.SessionId, CancellationToken.None));
        Assert.Null(await disabled.RotateAsync(rotated.RefreshToken, null, null, CancellationToken.None));
        Assert.NotNull((await dbContext.RefreshSessions.SingleAsync()).RevokedAt);
    }

    [Fact]
    public async Task RotateAsync_RevokesUnverifiedSessionWhenModeDisabled()
    {
        var fixture = await CreateFixtureAsync();
        await using var postgres = fixture.Postgres;
        await using var dbContext = fixture.DbContext;
        var userId = await AddConfirmedUserAsync(dbContext, fixture.Clock.UtcNow);
        var user = await dbContext.Users.SingleAsync(user => user.Id == userId);
        user.EmailConfirmed = false;
        await dbContext.SaveChangesAsync();
        var grant = await fixture.CreateService(true).CreateAsync(userId, null, null, CancellationToken.None);

        Assert.Null(await fixture.CreateService().RotateAsync(grant.RefreshToken, null, null, CancellationToken.None));
        Assert.NotNull((await dbContext.RefreshSessions.SingleAsync()).RevokedAt);
    }

    private static async Task<Fixture> CreateFixtureAsync()
    {
        var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();

        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), postgresOptions =>
                postgresOptions.MigrationsAssembly(typeof(WorkoutTrackerDbContext).Assembly.FullName))
            .Options;
        var dbContext = new WorkoutTrackerDbContext(options);
        await dbContext.Database.MigrateAsync();
        return new Fixture(postgres, dbContext, new MutableClock(DateTimeOffset.UtcNow));
    }

    private static async Task<Guid> AddConfirmedUserAsync(WorkoutTrackerDbContext dbContext, DateTimeOffset now)
    {
        var user = new WorkoutTrackerUser
        {
            Id = Guid.NewGuid(),
            UserName = "user@example.test",
            NormalizedUserName = "USER@EXAMPLE.TEST",
            Email = "user@example.test",
            NormalizedEmail = "USER@EXAMPLE.TEST",
            EmailConfirmed = true,
            Name = "Test User",
            CreatedAt = now,
            TermsAcceptedAt = now,
            TermsVersion = "terms-test",
            PrivacyPolicyVersion = "privacy-test",
            IsActive = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
        return user.Id;
    }

    private sealed record Fixture(PostgreSqlContainer Postgres, WorkoutTrackerDbContext DbContext, MutableClock Clock)
    {
        public RefreshSessionService CreateService(bool allowUnverifiedEmail = false) => new(
            DbContext,
            Clock,
            Options.Create(new SessionOptions { IdleTimeoutMinutes = 120, AbsoluteLifetimeDays = 30 }),
            new AuthenticationPolicy(allowUnverifiedEmail));
    }

    private sealed class MutableClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; private set; } = utcNow;
        public void Advance(TimeSpan amount) => UtcNow += amount;
    }
}