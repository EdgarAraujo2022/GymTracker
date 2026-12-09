using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class ExerciseConcurrencyTests
{
    [Fact]
    public async Task Create_WaitsForGroupInactivationAndDoesNotUseStaleTrackedState()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString()).Options;
        var user = Guid.NewGuid();
        int groupId;
        await using (var setup = new WorkoutTrackerDbContext(options))
        {
            await setup.Database.MigrateAsync();
            setup.Users.Add(new WorkoutTrackerUser { Id = user, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            var group = MuscleGroup.Create(user, "Peito", null);
            setup.MuscleGroups.Add(group);
            await setup.SaveChangesAsync();
            groupId = group.Id;
        }

        await using var requestDb = new WorkoutTrackerDbContext(options);
        Assert.True((await requestDb.MuscleGroups.SingleAsync(group => group.Id == groupId)).IsActive);
        await using var changeDb = new WorkoutTrackerDbContext(options);
        await using var transaction = await changeDb.Database.BeginTransactionAsync();
        var changed = await changeDb.MuscleGroups.SingleAsync(group => group.Id == groupId);
        changed.SetActive(false);
        await changeDb.SaveChangesAsync();

        var service = new ExerciseService(new ExerciseRepository(requestDb), new CurrentUser(user));
        var create = service.CreateAsync(groupId, "Supino", null, CancellationToken.None);
        try
        {
            Assert.NotSame(create, await Task.WhenAny(create, Task.Delay(300)));
        }
        finally
        {
            await transaction.CommitAsync();
        }
        Assert.Equal(ExerciseWriteStatus.InactiveMuscleGroup, (await create).Status);
        await using var verify = new WorkoutTrackerDbContext(options);
        Assert.Empty(await verify.Exercises.Where(exercise => exercise.UserId == user).ToListAsync());
    }

    private sealed class CurrentUser(Guid id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }
}
