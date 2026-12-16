using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class CardioPersistenceTests
{
    [Fact]
    public async Task Cardio_PersistsTimerIsolatesUsersAndAppearsInCalendar()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        var user = Guid.NewGuid();
        var other = Guid.NewGuid();
        var clock = new TestClock { UtcNow = new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero) };
        int exerciseId;
        await using (var setup = new WorkoutTrackerDbContext(options))
        {
            await setup.Database.MigrateAsync();
            setup.Users.AddRange(
                new WorkoutTrackerUser { Id = user, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = other, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await setup.SaveChangesAsync();
            var exercises = await new CardioRepository(setup).ListExercisesAsync(user, CancellationToken.None);
            Assert.Equal(4, exercises.Count);
            exerciseId = Assert.Single(exercises, item => item.Name == "Esteira").Id;
        }
        async Task<CardioResult> Start()
        {
            await using var db = new WorkoutTrackerDbContext(options);
            return await Service(db, user, clock).StartAsync(exerciseId, CancellationToken.None);
        }
        var starts = await Task.WhenAll(Start(), Start());
        var started = Assert.Single(starts, item => item.Status == CardioStatus.Success).Execution!;
        Assert.Single(starts, item => item.Status == CardioStatus.AlreadyActive);
        clock.UtcNow = clock.UtcNow.AddMinutes(2);
        await using (var db = new WorkoutTrackerDbContext(options))
        {
            Assert.Null(await Service(db, other, clock).GetAsync(started.Id, CancellationToken.None));
            Assert.Equal(CardioStatus.NotFound, (await Service(db, other, clock).PauseAsync(started.Id, CancellationToken.None)).Status);
            Assert.Equal(CardioStatus.Success, (await Service(db, user, clock).PauseAsync(started.Id, CancellationToken.None)).Status);
        }
        clock.UtcNow = clock.UtcNow.AddMinutes(10);
        await using (var db = new WorkoutTrackerDbContext(options))
        {
            var active = await Service(db, user, clock).ActiveAsync(CancellationToken.None);
            Assert.Equal(TimeSpan.FromMinutes(2).Ticks, active!.ElapsedTicks);
            Assert.Null(active.RunningSince);
            Assert.Equal(CardioStatus.Success, (await Service(db, user, clock).ResumeAsync(started.Id, CancellationToken.None)).Status);
        }
        clock.UtcNow = clock.UtcNow.AddMinutes(3);
        await using (var db = new WorkoutTrackerDbContext(options))
        {
            var result = await Service(db, user, clock).FinishAsync(started.Id, 1.2m, null, CancellationToken.None);
            Assert.Equal(TimeSpan.FromMinutes(5).Ticks, result.Execution!.ElapsedTicks);
        }
        await using (var db = new WorkoutTrackerDbContext(options))
        {
            var home = await new HomeService(new HomeRepository(db), new CurrentUser(user)).GetAsync(12, 2026, CancellationToken.None);
            Assert.Equal("Cardio", Assert.Single(home.Calendar).Type);
            var otherHome = await new HomeService(new HomeRepository(db), new CurrentUser(other)).GetAsync(12, 2026, CancellationToken.None);
            Assert.Empty(otherHome.Calendar);
            Assert.Equal(CardioStatus.Success, (await Service(db, user, clock).ManualAsync(exerciseId, 120, null, null, CancellationToken.None)).Status);
        }
        var next = await Start();
        await using (var db = new WorkoutTrackerDbContext(options))
        {
            Assert.Equal(CardioStatus.Success, await Service(db, user, clock).DiscardAsync(next.Execution!.Id, CancellationToken.None));
            Assert.Null(await Service(db, user, clock).ActiveAsync(CancellationToken.None));
        }
    }

    private static CardioService Service(WorkoutTrackerDbContext db, Guid id, IClock clock) =>
        new(new CardioRepository(db), new BodyMeasurementRepository(db), new CurrentUser(id), clock);

    private sealed class TestClock : IClock { public DateTimeOffset UtcNow { get; set; } }
    private sealed class CurrentUser(Guid id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }
}
