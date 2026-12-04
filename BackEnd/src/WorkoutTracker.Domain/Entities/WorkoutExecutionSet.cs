namespace WorkoutTracker.Domain.Entities;

public sealed class WorkoutExecutionSet
{
    private const decimal MaximumLoad = 9999999999999999.99m;
    private WorkoutExecutionSet() { }

    private WorkoutExecutionSet(
        int number, decimal load, int repetitions, string? observation, DateTimeOffset recordedAt)
    {
        Number = number;
        Update(load, repetitions, observation, recordedAt);
    }

    public int Id { get; private set; }
    public int WorkoutExecutionExerciseId { get; private set; }
    public WorkoutExecutionExercise WorkoutExecutionExercise { get; private set; } = null!;
    public int Number { get; private set; }
    public decimal Load { get; private set; }
    public int Repetitions { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public string? Observation { get; private set; }

    internal static WorkoutExecutionSet Create(
        int number, decimal load, int repetitions, string? observation, DateTimeOffset recordedAt) =>
        new(number, load, repetitions, observation, recordedAt);

    internal void Update(decimal load, int repetitions, string? observation, DateTimeOffset recordedAt)
    {
        if (load < 0 || load > MaximumLoad)
            throw new ArgumentOutOfRangeException(nameof(load));
        if (repetitions <= 0)
            throw new ArgumentOutOfRangeException(nameof(repetitions));
        if (observation?.Length > 500)
            throw new ArgumentException("A observação deve ter no máximo 500 caracteres.", nameof(observation));

        Load = load;
        Repetitions = repetitions;
        Observation = observation;
        RecordedAt = recordedAt.ToUniversalTime();
    }
}
