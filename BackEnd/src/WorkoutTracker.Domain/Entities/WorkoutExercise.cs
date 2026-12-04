namespace WorkoutTracker.Domain.Entities;

public sealed class WorkoutExercise
{
    private WorkoutExercise() { }

    private WorkoutExercise(
        Exercise exercise,
        int order,
        int sets,
        string repetitions,
        int restSeconds,
        string? observation)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        Exercise = exercise;
        ExerciseId = exercise.Id;
        Update(order, sets, repetitions, restSeconds, observation);
    }

    public int Id { get; private set; }
    public int WorkoutId { get; private set; }
    public Workout Workout { get; private set; } = null!;
    public int ExerciseId { get; private set; }
    public Exercise Exercise { get; private set; } = null!;
    public int Order { get; private set; }
    public int Sets { get; private set; }
    public string Repetitions { get; private set; } = string.Empty;
    public int RestSeconds { get; private set; }
    public string? Observation { get; private set; }
    public bool IsRemoved { get; private set; }

    internal void Update(int order, int sets, string repetitions, int restSeconds, string? observation)
    {
        if (IsRemoved)
            throw new InvalidOperationException("O exercício foi removido do treino.");
        if (order <= 0)
            throw new ArgumentOutOfRangeException(nameof(order));
        if (sets <= 0)
            throw new ArgumentOutOfRangeException(nameof(sets));
        if (string.IsNullOrWhiteSpace(repetitions) || repetitions.Length > 20)
            throw new ArgumentException("As repetições são obrigatórias e devem ter no máximo 20 caracteres.", nameof(repetitions));
        if (restSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(restSeconds));
        if (observation?.Length > 500)
            throw new ArgumentException("A observação deve ter no máximo 500 caracteres.", nameof(observation));

        Order = order;
        Sets = sets;
        Repetitions = repetitions.Trim();
        RestSeconds = restSeconds;
        Observation = observation;
    }

    internal void Remove() => IsRemoved = true;

    public static WorkoutExercise Create(
        Exercise exercise,
        int order,
        int sets,
        string repetitions,
        int restSeconds,
        string? observation) =>
        new(exercise, order, sets, repetitions, restSeconds, observation);
}
