using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Services;

/// <summary>
/// Estimativa de gasto calórico total (inclui o repouso): MET × peso corporal (kg) × horas.
/// As regras estão em Docs/Funcionalidades/estimativaCalorias.md.
/// </summary>
public static class CalorieEstimator
{
    private const double MinimumStrengthMet = 3.5;
    private const double MaximumStrengthMet = 6;
    private const double SecondsPerRepetition = 3;
    private const double MaximumMinutesPerSet = 5;
    private const double DefaultCardioMet = 5;
    private const double MaximumTreadmillSpeedKmH = 20;
    private const double RunningSpeedKmH = 7;

    /// <summary>Retorna nulo quando não há execução concluída, séries ou peso corporal.</summary>
    public static int? ForWorkout(WorkoutExecution execution, decimal? bodyWeightKg)
    {
        var sets = execution.Exercises.SelectMany(exercise => exercise.Sets.Select(set => (Set: set, RestSeconds: exercise.PlannedRestSeconds))).ToList();
        if (execution.FinishedAt is null || sets.Count == 0 || bodyWeightKg is not > 0) return null;

        var weight = (double)bodyWeightKg.Value;
        var minutes = Math.Max(
            RecordedMinutes(execution.StartedAt, sets.Select(item => item.Set.RecordedAt)),
            sets.Sum(item => Math.Min(MaximumMinutesPerSet, (item.Set.Repetitions * SecondsPerRepetition + item.RestSeconds) / 60)));
        var volume = sets.Sum(item => (double)item.Set.Load * item.Set.Repetitions);
        var met = Math.Min(MaximumStrengthMet, MinimumStrengthMet + volume / (weight * minutes));
        return Calories(met, weight, minutes / 60);
    }

    /// <summary>Retorna nulo quando a atividade não foi concluída ou não há peso corporal.</summary>
    public static int? ForCardio(CardioExecution execution, decimal? bodyWeightKg)
    {
        if (execution.FinishedAt is null || execution.ElapsedTicks <= 0 || bodyWeightKg is not > 0) return null;
        var hours = TimeSpan.FromTicks(execution.ElapsedTicks).TotalHours;
        var met = execution.ExerciseName.Trim().ToUpperInvariant() switch
        {
            "ESTEIRA" => TreadmillMet(execution.DistanceKm, hours),
            "BICICLETA" => 7,
            "ELÍPTICO" => 5,
            "ESCADA" => 9,
            _ => DefaultCardioMet
        };
        return Calories(met, (double)bodyWeightKg.Value, hours);
    }

    /// <summary>Soma os intervalos entre séries, limitando cada um para ignorar treinos esquecidos abertos.</summary>
    private static double RecordedMinutes(DateTimeOffset startedAt, IEnumerable<DateTimeOffset> recordedAt)
    {
        var previous = startedAt;
        var minutes = 0d;
        foreach (var current in recordedAt.Order())
        {
            minutes += Math.Clamp((current - previous).TotalMinutes, 0, MaximumMinutesPerSet);
            previous = current;
        }
        return minutes;
    }

    /// <summary>Equações do ACSM para caminhada e corrida no plano; sem distância, caminhada rápida.</summary>
    private static double TreadmillMet(decimal? distanceKm, double hours)
    {
        if (distanceKm is not > 0) return 4.3;
        var speed = Math.Min(MaximumTreadmillSpeedKmH, (double)distanceKm.Value / hours);
        var metersPerMinute = speed * 1000 / 60;
        return (metersPerMinute * (speed < RunningSpeedKmH ? 0.1 : 0.2) + 3.5) / 3.5;
    }

    private static int Calories(double met, double weight, double hours) =>
        (int)Math.Min(int.MaxValue, Math.Round(met * weight * hours));
}
