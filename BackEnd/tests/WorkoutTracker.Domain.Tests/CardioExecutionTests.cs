using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class CardioExecutionTests
{
    [Fact]
    public void Timer_AccumulatesOnlyRunningTimeAndPreservesExerciseSnapshot()
    {
        var user = Guid.NewGuid();
        var exercise = Exercise.Create(user, 1, "Esteira", null);
        exercise.SetImageReference("/assets/img/treino/cardio_esteira.png");
        var now = new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
        var execution = CardioExecution.Start(user, exercise, now);
        exercise.Update(1, "Alterado", null);
        execution.Pause(now.AddMinutes(2));
        execution.Resume(now.AddMinutes(7));
        execution.Complete(now.AddMinutes(10), 1.5m, "  Bom  ");

        Assert.Equal("Esteira", execution.ExerciseName);
        Assert.Equal("/assets/img/treino/cardio_esteira.png", execution.ImageReference);
        Assert.Equal(TimeSpan.FromMinutes(5).Ticks, execution.ElapsedTicks);
        Assert.Null(execution.RunningSince);
        Assert.Equal(1.5m, execution.DistanceKm);
        Assert.Equal("Bom", execution.Observation);
        Assert.Throws<InvalidOperationException>(() => execution.Resume(now));
        Assert.Throws<InvalidOperationException>(() => execution.Complete(now, null, null));
    }

    [Fact]
    public void Manual_UsesCurrentTimestampAndProvidedDuration()
    {
        var user = Guid.NewGuid();
        var exercise = Exercise.Create(user, 1, "Bicicleta", null);
        var now = new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
        var execution = CardioExecution.Manual(user, exercise, now, 90, null, null);
        Assert.Equal(now, execution.FinishedAt);
        Assert.Equal(TimeSpan.FromSeconds(90).Ticks, execution.ElapsedTicks);
    }
}
