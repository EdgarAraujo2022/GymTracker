using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class BodyMeasurementPersistenceTests
{
    [Fact]
    public async Task Measurements_PersistIsolateUsersAndRejectDuplicateDates()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        var user = Guid.NewGuid();
        var other = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 15);
        var weight = new BodyMeasurementValues(80.55m, null, null, null, null, null, null, null);
        await using (var setup = new WorkoutTrackerDbContext(options))
        {
            await setup.Database.MigrateAsync();
            setup.Users.AddRange(
                new WorkoutTrackerUser { Id = user, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = other, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await setup.SaveChangesAsync();
        }

        async Task<bool> Create(Guid owner, DateOnly on)
        {
            await using var db = new WorkoutTrackerDbContext(options);
            var repository = new BodyMeasurementRepository(db);
            repository.Add(BodyMeasurement.Create(owner, on, weight));
            return await repository.TrySaveAsync(CancellationToken.None);
        }
        Assert.True(await Create(user, date.AddDays(-7)));
        Assert.True(await Create(user, date));
        Assert.False(await Create(user, date));
        Assert.True(await Create(other, date));

        await using (var db = new WorkoutTrackerDbContext(options))
        {
            var repository = new BodyMeasurementRepository(db);
            var items = await repository.ListAsync(user, CancellationToken.None);
            Assert.Equal([date, date.AddDays(-7)], items.Select(item => item.MeasuredOn));
            Assert.Equal(80.55m, items[0].WeightKg);
            Assert.Null(await repository.FindAsync(other, items[0].Id, CancellationToken.None));
            Assert.Equal(80.55m, await repository.FindWeightAsync(user, date.AddDays(30), CancellationToken.None));
            Assert.Equal(80.55m, await repository.FindWeightAsync(user, date.AddDays(-30), CancellationToken.None));
            Assert.Null(await repository.FindWeightAsync(Guid.NewGuid(), date, CancellationToken.None));
            var older = (await repository.FindAsync(user, items[1].Id, CancellationToken.None))!;
            older.Update(date, weight);
            Assert.False(await repository.TrySaveAsync(CancellationToken.None));
        }

        var exam = new BodyComposition { ExamType = BodyExamType.InBodyMyNutri, BodyFatPercent = 24.4m, BasalMetabolicRateKcal = 1961, LeanTrunkKg = 32.48m };
        foreach (var expected in new[] { exam, exam with { BodyFatPercent = 25.8m, Score = 82 }, null })
        {
            await using (var db = new WorkoutTrackerDbContext(options))
            {
                var repository = new BodyMeasurementRepository(db);
                var id = (await repository.ListAsync(user, CancellationToken.None))[0].Id;
                (await repository.FindAsync(user, id, CancellationToken.None))!.Update(date, weight with { Composition = expected });
                Assert.True(await repository.TrySaveAsync(CancellationToken.None));
            }
            await using var verify = new WorkoutTrackerDbContext(options);
            Assert.Equal(expected, (await new BodyMeasurementRepository(verify).ListAsync(user, CancellationToken.None))[0].Composition);
        }
    }
}
