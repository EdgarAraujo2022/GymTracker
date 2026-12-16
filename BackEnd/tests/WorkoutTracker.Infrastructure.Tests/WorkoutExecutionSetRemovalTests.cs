using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class WorkoutExecutionSetRemovalTests
{
    /// <summary>Verifica o mapeamento pelo rastreamento do EF, sem abrir conexão com o banco.</summary>
    [Fact]
    public void RemovedSet_IsTrackedForDeletion()
    {
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql("Host=unused.invalid").Options;
        using var db = new WorkoutTrackerDbContext(options);
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", null);
        var workout = Workout.Create(
            group, "Treino A", null, 1, [WorkoutExercise.Create(exercise, 1, 2, "10", 60, null)]);
        var execution = WorkoutExecution.Start(workout, DateTimeOffset.UtcNow);
        var executionExercise = Assert.Single(execution.Exercises);
        execution.RecordSet(executionExercise.Id, 1, 60, 10, null, DateTimeOffset.UtcNow);
        execution.RecordSet(executionExercise.Id, 2, 60, 10, null, DateTimeOffset.UtcNow);
        db.Add(execution);
        var id = 0;
        foreach (var entry in db.ChangeTracker.Entries().ToList())
        {
            if (entry.Metadata.FindProperty("Id")?.ClrType != typeof(int)) continue;
            entry.Property("Id").CurrentValue = ++id;
            entry.Property("Id").IsTemporary = false;
        }
        db.ChangeTracker.AcceptAllChanges();

        Assert.True(execution.RemoveSet(executionExercise.Id, 1));
        db.ChangeTracker.DetectChanges();

        var changed = Assert.Single(db.ChangeTracker.Entries(), entry => entry.State != EntityState.Unchanged);
        Assert.Equal(EntityState.Deleted, changed.State);
        Assert.Equal(1, Assert.IsType<WorkoutExecutionSet>(changed.Entity).Number);
    }
}
