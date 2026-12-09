namespace WorkoutTracker.Domain.Entities;

public sealed class CardioExecution
{
    private CardioExecution() { }

    public int Id { get; private set; }
    public Guid UserId { get; private set; }
    public int ExerciseId { get; private set; }
    public string ExerciseName { get; private set; } = string.Empty;
    public string? ImageReference { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? RunningSince { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public long ElapsedTicks { get; private set; }
    public decimal? DistanceKm { get; private set; }
    public string? Observation { get; private set; }

    public static CardioExecution Start(Guid userId, Exercise exercise, DateTimeOffset now) =>
        new()
        {
            UserId = userId,
            ExerciseId = exercise.Id,
            ExerciseName = exercise.Name,
            ImageReference = exercise.ImageReference,
            StartedAt = now,
            RunningSince = now
        };

    public static CardioExecution Manual(Guid userId, Exercise exercise, DateTimeOffset now, int seconds, decimal? distanceKm, string? observation)
    {
        var execution = Start(userId, exercise, now);
        execution.RunningSince = null;
        execution.ElapsedTicks = TimeSpan.FromSeconds(seconds).Ticks;
        execution.Complete(now, distanceKm, observation);
        return execution;
    }

    public void Pause(DateTimeOffset now)
    {
        if (FinishedAt is not null || RunningSince is null) throw new InvalidOperationException("Cardio não está em execução.");
        ElapsedTicks += Math.Max(0, (now - RunningSince.Value).Ticks);
        RunningSince = null;
    }

    public void Resume(DateTimeOffset now)
    {
        if (FinishedAt is not null || RunningSince is not null) throw new InvalidOperationException("Cardio não está pausado.");
        RunningSince = now;
    }

    public void Complete(DateTimeOffset now, decimal? distanceKm, string? observation)
    {
        if (FinishedAt is not null) throw new InvalidOperationException("Cardio já foi concluído.");
        if (RunningSince is not null) Pause(now);
        FinishedAt = now;
        DistanceKm = distanceKm;
        Observation = string.IsNullOrWhiteSpace(observation) ? null : observation.Trim();
    }
}
