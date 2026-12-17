using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;
using WorkoutExecutionEntity = WorkoutTracker.Domain.Entities.WorkoutExecution;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class WorkoutExecutionPersistenceTests
{
    [Fact]
    public async Task MaintenanceMigration_PreservesExistingWorkoutAndComposition()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString()).Options;
        var userId = Guid.NewGuid();
        int workoutId, exerciseId;
        await using (var legacy = new WorkoutTrackerDbContext(options))
        {
            await legacy.GetService<IMigrator>().MigrateAsync("AddWorkoutExecution");
            legacy.Users.Add(new WorkoutTrackerUser
            {
                Id = userId, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1"
            });
            var group = WorkoutGroup.Create(userId, "Grupo", null);
            var muscle = MuscleGroup.Create(userId, "Peito", null);
            legacy.WorkoutGroups.Add(group);
            legacy.MuscleGroups.Add(muscle);
            await legacy.SaveChangesAsync();
            var workout = Workout.Create(group, "Treino existente", "Preservar", 1, []);
            legacy.Workouts.Add(workout);
            await legacy.SaveChangesAsync();
            workoutId = workout.Id;
            await legacy.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "Exercises" ("MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                VALUES ({muscle.Id}, 'Supino', NULL, TRUE, NULL)
                """);
            exerciseId = await legacy.Database.SqlQuery<int>($"""SELECT "Id" AS "Value" FROM "Exercises" WHERE "MuscleGroupId" = {muscle.Id}""").SingleAsync();
            await legacy.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "WorkoutExercises"
                    ("WorkoutId", "ExerciseId", "Order", "Sets", "Repetitions", "RestSeconds", "Observation")
                VALUES ({workoutId}, {exerciseId}, 1, 3, '8-10', 60, 'Original')
                """);
        }

        await using var upgraded = new WorkoutTrackerDbContext(options);
        await upgraded.Database.MigrateAsync();
        Assert.False(upgraded.Database.HasPendingModelChanges());
        var preserved = await upgraded.Workouts.Include(item => item.Exercises).SingleAsync();
        Assert.Equal(workoutId, preserved.Id);
        Assert.Equal("Treino existente", preserved.Name);
        Assert.Equal("Preservar", preserved.Description);
        Assert.True(preserved.IsActive);
        var association = Assert.Single(preserved.Exercises);
        Assert.Equal(exerciseId, association.ExerciseId);
        Assert.False(association.IsRemoved);
        Assert.Equal(1, association.Order);
        Assert.Equal(3, association.Sets);
        Assert.Equal("8-10", association.Repetitions);
        Assert.Equal(60, association.RestSeconds);
        Assert.Equal("Original", association.Observation);
        var preservedExercise = await upgraded.Exercises.SingleAsync(item => item.Id == exerciseId);
        Assert.Equal(userId, preservedExercise.UserId);
    }

    [Fact]
    public async Task Execution_HomeAndCycleResetPreserveHistoryAndIsolateOwners()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString()).Options;
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero));
        int groupId;
        int workoutId;

        await using (var setup = new WorkoutTrackerDbContext(options))
        {
            await setup.Database.MigrateAsync();
            setup.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await setup.SaveChangesAsync();

            var group = WorkoutGroup.Create(userA, "Grupo atual", null);
            group.Select();
            setup.WorkoutGroups.Add(group);
            var muscleGroup = MuscleGroup.Create(userA, "Peito", null);
            setup.MuscleGroups.Add(muscleGroup);
            await setup.SaveChangesAsync();

            var exercise = Exercise.Create(userA, muscleGroup.Id, "Supino reto", null);
            setup.Exercises.Add(exercise);
            await setup.SaveChangesAsync();

            var workout = Workout.Create(
                group,
                "Treino A",
                null,
                1,
                [WorkoutExercise.Create(exercise, 1, 3, "8-10", 60, "Controlar a descida")]);
            setup.Workouts.Add(workout);
            await setup.SaveChangesAsync();
            groupId = group.Id;
            workoutId = workout.Id;
        }

        async Task<StartExecutionResult> StartAsync(Guid userId)
        {
            await using var context = new WorkoutTrackerDbContext(options);
            return await ExecutionService(context, userId, clock).StartAsync(workoutId, CancellationToken.None);
        }

        var starts = await Task.WhenAll(StartAsync(userA), StartAsync(userA));
        Assert.Single(starts, result => result.Status == StartExecutionStatus.Started);
        Assert.Single(starts, result => result.Status == StartExecutionStatus.AlreadyInProgress);
        Assert.Equal(StartExecutionStatus.NotFound, (await StartAsync(userB)).Status);
        var started = Assert.Single(starts, result => result.Status == StartExecutionStatus.Started).Execution!;
        var executionExerciseId = Assert.Single(started.Exercises).Id;
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var otherUserService = ExecutionService(context, userB, clock);
            Assert.Null(await otherUserService.GetAsync(started.Id, CancellationToken.None));
            Assert.Equal(ExecutionMutationStatus.NotFound,
                (await otherUserService.RecordSetAsync(
                    started.Id, executionExerciseId, 1, 80m, 8, null, CancellationToken.None)).Status);
        }

        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = ExecutionService(context, userA, clock);
            var recorded = await service.RecordSetAsync(
                started.Id, executionExerciseId, 1, 80m, 9, "Última repetição difícil", CancellationToken.None);
            Assert.Equal(ExecutionMutationStatus.Updated, recorded.Status);
            Assert.Equal("Supino reto", Assert.Single(recorded.Execution!.Exercises).ExerciseName);
        }

        async Task<ExecutionMutationResult> RecordAsync(decimal load, int reps)
        {
            await using var context = new WorkoutTrackerDbContext(options);
            return await ExecutionService(context, userA, clock).RecordSetAsync(
                started.Id, executionExerciseId, 1, load, reps, null, CancellationToken.None);
        }
        var concurrentWrites = await Task.WhenAll(RecordAsync(81m, 8), RecordAsync(82m, 10));
        Assert.All(concurrentWrites, result => Assert.Equal(ExecutionMutationStatus.Updated, result.Status));

        async Task<ExecutionMutationResult> FinishAsync()
        {
            await using var context = new WorkoutTrackerDbContext(options);
            return await ExecutionService(context, userA, clock).FinishAsync(started.Id, CancellationToken.None);
        }
        var finishes = await Task.WhenAll(FinishAsync(), FinishAsync());
        Assert.Single(finishes, result => result.Status == ExecutionMutationStatus.Updated);
        Assert.Single(finishes, result => result.Status == ExecutionMutationStatus.Completed);
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            Assert.Equal(ExecutionMutationStatus.Completed,
                (await ExecutionService(context, userA, clock).RecordSetAsync(
                    started.Id, executionExerciseId, 2, 80m, 8, null, CancellationToken.None)).Status);
        }

        var repeatedExecution = await StartAsync(userA);
        Assert.Equal(StartExecutionStatus.Started, repeatedExecution.Status);
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var home = new HomeService(new HomeRepository(context), new CurrentUser(userA));
            var activeHome = await home.GetAsync(12, 2026, CancellationToken.None);
            Assert.True(Assert.Single(activeHome.WorkoutSequence).IsInProgress);
            Assert.False(activeHome.CanResetCycle);
            Assert.Equal(CycleResetStatus.InProgress, await home.ResetCycleAsync(groupId, CancellationToken.None));
            var service = ExecutionService(context, userA, clock);
            Assert.Equal(ExecutionDeletionStatus.InProgress,
                await service.DeleteAsync(repeatedExecution.Execution!.Id, CancellationToken.None));
            Assert.Equal(ExecutionMutationStatus.Updated,
                (await service.FinishAsync(repeatedExecution.Execution!.Id, CancellationToken.None)).Status);
        }

        await using (var change = new WorkoutTrackerDbContext(options))
        {
            var exercise = await change.Exercises.SingleAsync(item => item.UserId == userA);
            var muscleGroup = await change.MuscleGroups.SingleAsync(item => item.UserId == userA);
            exercise.Update(muscleGroup.Id, "Supino renomeado", null);
            var workout = await change.Workouts.SingleAsync();
            workout.Update("Treino renomeado", null, 1);
            await change.SaveChangesAsync();
        }

        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var execution = await ExecutionService(context, userA, clock).GetAsync(started.Id, CancellationToken.None);
            Assert.Equal("Treino A", execution!.WorkoutName);
            Assert.Equal("Supino reto", Assert.Single(execution.Exercises).ExerciseName);
            Assert.Contains(
                Assert.Single(Assert.Single(execution.Exercises).Sets).Load,
                new[] { 81m, 82m });
        }

        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var home = new HomeService(new HomeRepository(context), new CurrentUser(userA));
            var response = await home.GetAsync(12, 2026, CancellationToken.None);
            Assert.Equal(groupId, response.CurrentWorkoutGroup!.Id);
            Assert.True(response.CanResetCycle);
            Assert.True(Assert.Single(response.WorkoutSequence).IsCompleted);
            Assert.Equal(2, response.Calendar.Count);
            Assert.All(response.Calendar, item => Assert.Equal("Treino A", item.WorkoutName));

            var otherUserHome = new HomeService(new HomeRepository(context), new CurrentUser(userB));
            var otherUserResponse = await otherUserHome.GetAsync(12, 2026, CancellationToken.None);
            Assert.Null(otherUserResponse.CurrentWorkoutGroup);
            Assert.Empty(otherUserResponse.Calendar);

            Assert.Equal(CycleResetStatus.Advanced, await home.AdvanceCycleAsync(groupId, CancellationToken.None));
            Assert.Equal(2, (await home.GetAsync(12, 2026, CancellationToken.None)).CurrentWorkoutGroup!.CycleNumber);
            Assert.Equal(CycleResetStatus.Reset, await home.ResetCycleAsync(groupId, CancellationToken.None));
            var reset = await home.GetAsync(12, 2026, CancellationToken.None);
            Assert.Equal(1, reset.CurrentWorkoutGroup!.CycleNumber);
            Assert.False(Assert.Single(reset.WorkoutSequence).IsCompleted);
            Assert.Equal(2, reset.Calendar.Count);
            Assert.Equal(CycleResetStatus.NothingCompleted, await home.ResetCycleAsync(groupId, CancellationToken.None));
        }

        var third = (await StartAsync(userA)).Execution!;
        await using (var context = new WorkoutTrackerDbContext(options))
            await ExecutionService(context, userA, clock).FinishAsync(third.Id, CancellationToken.None);
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var home = new HomeService(new HomeRepository(context), new CurrentUser(userA));
            Assert.True(Assert.Single((await home.GetAsync(12, 2026, CancellationToken.None)).WorkoutSequence).IsCompleted);
            Assert.Equal(ExecutionDeletionStatus.NotFound,
                await ExecutionService(context, userB, clock).DeleteAsync(third.Id, CancellationToken.None));
            Assert.Equal(ExecutionDeletionStatus.Deleted,
                await ExecutionService(context, userA, clock).DeleteAsync(third.Id, CancellationToken.None));
            Assert.Equal(ExecutionDeletionStatus.Deleted,
                await ExecutionService(context, userA, clock).DeleteAsync(started.Id, CancellationToken.None));
            var afterDeletion = await home.GetAsync(12, 2026, CancellationToken.None);
            Assert.False(Assert.Single(afterDeletion.WorkoutSequence).IsCompleted);
            Assert.Equal(repeatedExecution.Execution!.Id, Assert.Single(afterDeletion.Calendar).ExecutionId);
            Assert.False(await context.WorkoutExecutionSets.AnyAsync(
                item => item.WorkoutExecutionExercise.WorkoutExecutionId == started.Id));
        }
    }

    private static WorkoutExecutionService ExecutionService(
        WorkoutTrackerDbContext db, Guid userId, IClock clock) =>
        new(new WorkoutExecutionRepository(db), new BodyMeasurementRepository(db), new CurrentUser(userId), clock);

    private sealed class CurrentUser(Guid id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow => utcNow;
    }
}
