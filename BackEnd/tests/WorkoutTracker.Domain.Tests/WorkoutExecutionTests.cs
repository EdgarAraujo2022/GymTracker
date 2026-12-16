using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class WorkoutExecutionTests
{
    [Fact]
    public void Execution_SnapshotsPlanAndAllowsExtraOrUpdatedRealSets()
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", "Descrição");
        var workoutExercise = WorkoutExercise.Create(exercise, 1, 3, "8-10", 60, "Controlar");
        var workout = Workout.Create(group, "Treino A", null, 1, [workoutExercise]);
        var startedAt = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
        var execution = WorkoutExecution.Start(workout, startedAt);
        var executionExercise = Assert.Single(execution.Exercises);

        exercise.Update(1, "Supino alterado", null);
        workout.Update("Treino alterado", null, 2);

        Assert.Equal("Treino A", execution.WorkoutNameSnapshot);
        Assert.Equal("Supino", executionExercise.ExerciseNameSnapshot);
        Assert.Equal(3, executionExercise.PlannedSets);
        Assert.Equal("8-10", executionExercise.PlannedRepetitions);

        execution.RecordSet(executionExercise.Id, 4, 82.5m, 8, null, startedAt.AddMinutes(1));
        execution.RecordSet(executionExercise.Id, 4, 85m, 9, "Atualizada", startedAt.AddMinutes(2));
        var recordedSet = Assert.Single(executionExercise.Sets);
        Assert.Equal(4, recordedSet.Number);
        Assert.Equal(85m, recordedSet.Load);
        Assert.Equal(9, recordedSet.Repetitions);
        Assert.Equal("Atualizada", recordedSet.Observation);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            execution.RecordSet(executionExercise.Id, 5, -1m, 8, null, startedAt.AddMinutes(3)));
        Assert.Throws<InvalidOperationException>(() =>
            execution.RecordSet(int.MaxValue, 5, 80m, 8, null, startedAt.AddMinutes(3)));
    }

    [Fact]
    public void RemoveSet_DeletesOnlyTheGivenSetWhileInProgress()
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", null);
        var workout = Workout.Create(
            group, "Treino A", null, 1, [WorkoutExercise.Create(exercise, 1, 3, "10", 60, null)]);
        var startedAt = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
        var execution = WorkoutExecution.Start(workout, startedAt);
        var executionExercise = Assert.Single(execution.Exercises);
        for (var number = 1; number <= 3; number++)
            execution.RecordSet(executionExercise.Id, number, 60, 10, null, startedAt.AddMinutes(number));

        Assert.True(execution.RemoveSet(executionExercise.Id, 2));
        Assert.Equal([1, 3], executionExercise.Sets.Select(item => item.Number));
        Assert.False(execution.RemoveSet(executionExercise.Id, 2));
        Assert.False(execution.RemoveSet(int.MaxValue, 1));

        execution.Finish(startedAt.AddHours(1));
        Assert.Throws<InvalidOperationException>(() => execution.RemoveSet(executionExercise.Id, 1));
        Assert.Equal(2, executionExercise.Sets.Count);
    }

    [Fact]
    public void CompletedExecution_RejectsFurtherChangesAndCannotFinishTwice()
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", null);
        var workout = Workout.Create(
            group,
            "Treino A",
            null,
            1,
            [WorkoutExercise.Create(exercise, 1, 1, "10", 60, null)]);
        var startedAt = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
        var execution = WorkoutExecution.Start(workout, startedAt);
        execution.Finish(startedAt.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            execution.RecordSet(Assert.Single(execution.Exercises).Id, 1, 20, 10, null, startedAt.AddHours(1)));
        Assert.Throws<InvalidOperationException>(() => execution.Finish(startedAt.AddHours(2)));
    }

    [Fact]
    public void CompositionChanges_PreserveActiveSnapshotAndKeepRemovedAssociations()
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", null);
        var planned = WorkoutExercise.Create(exercise, 1, 3, "8-10", 60, "Original", 50.5m);
        var workout = Workout.Create(group, "Treino A", null, 1, [planned]);
        var execution = WorkoutExecution.Start(workout, DateTimeOffset.UtcNow);

        workout.UpdateExercise(planned.Id, 2, 5, "12", 90, "Novo", 75m);
        var snapshot = Assert.Single(execution.Exercises);
        Assert.Equal(1, snapshot.Order);
        Assert.Equal(3, snapshot.PlannedSets);
        Assert.Equal("8-10", snapshot.PlannedRepetitions);
        Assert.Equal(60, snapshot.PlannedRestSeconds);
        Assert.Equal("Original", snapshot.PlannedObservation);
        Assert.Equal(50.5m, snapshot.PlannedWeight);
        Assert.Equal(75m, planned.SuggestedWeight);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            workout.UpdateExercise(planned.Id, 1, 0, "12", 90, null));
        Assert.Equal(5, planned.Sets);
        Assert.Throws<InvalidOperationException>(() =>
            workout.AddExercise(WorkoutExercise.Create(exercise, 3, 1, "10", 30, null)));

        workout.RemoveExercise(planned.Id);
        Assert.True(Assert.Single(workout.Exercises).IsRemoved);
        Assert.Throws<InvalidOperationException>(() => WorkoutExecution.Start(workout, DateTimeOffset.UtcNow));
        workout.AddExercise(WorkoutExercise.Create(exercise, 1, 2, "15", 45, null));
        Assert.Equal(2, workout.Exercises.Count);
        var next = WorkoutExecution.Start(workout, DateTimeOffset.UtcNow);
        Assert.Equal(2, Assert.Single(next.Exercises).PlannedSets);
        Assert.Equal(3, snapshot.PlannedSets);

        workout.SetActive(false);
        Assert.Throws<InvalidOperationException>(() => WorkoutExecution.Start(workout, DateTimeOffset.UtcNow));
        execution.RecordSet(snapshot.Id, 1, 20, 10, null, DateTimeOffset.UtcNow);
        execution.Finish(DateTimeOffset.UtcNow);
        Assert.Single(snapshot.Sets);
    }

    [Fact]
    public void SuggestedWeight_AllowsMissingAndZeroButRejectsInvalidValues()
    {
        var exercise = Exercise.Create(Guid.NewGuid(), 1, "Supino", null);
        Assert.Null(WorkoutExercise.Create(exercise, 1, 1, "10", 0, null).SuggestedWeight);
        Assert.Equal(0m, WorkoutExercise.Create(exercise, 1, 1, "10", 0, null, 0).SuggestedWeight);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WorkoutExercise.Create(exercise, 1, 1, "10", 0, null, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WorkoutExercise.Create(exercise, 1, 1, "10", 0, null, 1.234m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WorkoutExercise.Create(exercise, 1, 1, "10", 0, null, 10000000000000000m));
    }
}
