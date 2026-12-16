using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Domain.Services;

namespace WorkoutTracker.Domain.Tests;

public sealed class CalorieEstimatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 140)]    // Sem carga: 3,5 MET × 80 kg × 0,5 h
    [InlineData(24, 180)]   // Volume 2.400 ÷ (80 × 30) = +1 MET
    [InlineData(500, 240)]  // Limitado a 6 MET
    public void Workout_UsesVolumeRelativeToBodyWeight(int load, int expected) =>
        Assert.Equal(expected, CalorieEstimator.ForWorkout(Workout(load, sets: 10, minutesBetween: 3), 80));

    [Fact]
    public void Workout_IgnoresLongPausesAndForgottenFinish()
    {
        // Dez séries com uma hora entre elas contam no máximo cinco minutos cada.
        Assert.Equal(233, CalorieEstimator.ForWorkout(Workout(0, sets: 10, minutesBetween: 60), 80));
    }

    [Fact]
    public void Workout_UsesPlannedPaceWhenSetsAreRecordedTogether()
    {
        // 10 séries × (10 repetições × 3 s + 60 s de descanso) = 15 minutos.
        Assert.Equal(70, CalorieEstimator.ForWorkout(Workout(0, sets: 10, minutesBetween: 0), 80));
    }

    [Fact]
    public void Workout_RequiresCompletionSetsAndWeight()
    {
        Assert.Null(CalorieEstimator.ForWorkout(Workout(40, 3, 3), null));
        Assert.Null(CalorieEstimator.ForWorkout(Workout(40, 0, 3), 80));
        Assert.Null(CalorieEstimator.ForWorkout(Workout(40, 3, 3, finish: false), 80));
    }

    [Theory]
    [InlineData("Esteira", null, 172)]
    [InlineData("Esteira", "2.5", 135)]  // 5 km/h, caminhada
    [InlineData("Esteira", "5", 421)]    // 10 km/h, corrida
    [InlineData("Bicicleta", null, 280)]
    [InlineData("Elíptico", null, 200)]
    [InlineData("Escada", null, 360)]
    [InlineData("Remo", null, 200)]
    public void Cardio_UsesActivityDurationAndTreadmillSpeed(string name, string? distance, int expected)
    {
        decimal? km = distance is null ? null : decimal.Parse(distance, System.Globalization.CultureInfo.InvariantCulture);
        var exercise = Exercise.Create(Guid.NewGuid(), 1, name, null);
        var execution = CardioExecution.Manual(Guid.NewGuid(), exercise, Start, 1800, km, null);
        Assert.Equal(expected, CalorieEstimator.ForCardio(execution, 80));
        Assert.Null(CalorieEstimator.ForCardio(execution, null));
    }

    [Fact]
    public void Cardio_RequiresCompletion() => Assert.Null(CalorieEstimator.ForCardio(
        CardioExecution.Start(Guid.NewGuid(), Exercise.Create(Guid.NewGuid(), 1, "Esteira", null), Start), 80));

    private static WorkoutExecution Workout(int load, int sets, int minutesBetween, bool finish = true)
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Grupo", null);
        var exercise = Exercise.Create(group.UserId, 1, "Supino", null);
        var workout = Domain.Entities.Workout.Create(group, "Treino", null, 1, [WorkoutExercise.Create(exercise, 1, 3, "10", 60, null)]);
        var execution = WorkoutExecution.Start(workout, Start);
        var id = execution.Exercises.Single().Id;
        for (var number = 1; number <= sets; number++)
            execution.RecordSet(id, number, load, 10, null, Start.AddMinutes(number * minutesBetween));
        if (finish) execution.Finish(Start.AddDays(1));
        return execution;
    }
}
