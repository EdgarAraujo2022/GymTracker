namespace WorkoutTracker.Domain.Entities;

public sealed class WorkoutExecution
{
    private const decimal MaximumLoad = 9999999999999999.99m;
    private readonly List<WorkoutExecutionExercise> exercises = [];

    private WorkoutExecution() { }

    private WorkoutExecution(
        int workoutId,
        int cycleNumber,
        string workoutNameSnapshot,
        string workoutGroupNameSnapshot,
        DateTimeOffset startedAt,
        IEnumerable<WorkoutExecutionExercise> exercises)
    {
        WorkoutId = workoutId;
        CycleNumber = cycleNumber;
        WorkoutNameSnapshot = workoutNameSnapshot;
        WorkoutGroupNameSnapshot = workoutGroupNameSnapshot;
        StartedAt = startedAt.ToUniversalTime();
        Status = WorkoutExecutionStatus.InProgress;
        this.exercises.AddRange(exercises);
    }

    public int Id { get; private set; }
    public int WorkoutId { get; private set; }
    public Workout Workout { get; private set; } = null!;
    public int CycleNumber { get; private set; }
    public string WorkoutNameSnapshot { get; private set; } = string.Empty;
    public string WorkoutGroupNameSnapshot { get; private set; } = string.Empty;
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public WorkoutExecutionStatus Status { get; private set; }
    public IReadOnlyCollection<WorkoutExecutionExercise> Exercises => exercises;

    public static WorkoutExecution Start(Workout workout, DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(workout);
        if (!workout.Exercises.Any(item => !item.IsRemoved))
            throw new InvalidOperationException("Um treino sem exercícios não pode ser iniciado.");
        if (!workout.IsActive || !workout.WorkoutGroup.IsActive)
            throw new InvalidOperationException("O treino ou seu grupo está inativo.");

        var snapshots = workout.Exercises
            .Where(item => !item.IsRemoved)
            .OrderBy(item => item.Order)
            .Select(item => WorkoutExecutionExercise.Create(item));
        return new WorkoutExecution(
            workout.Id,
            workout.WorkoutGroup.CurrentCycleNumber,
            workout.Name,
            workout.WorkoutGroup.Name,
            startedAt,
            snapshots);
    }

    public void RecordSet(
        int executionExerciseId,
        int setNumber,
        decimal load,
        int repetitions,
        string? observation,
        DateTimeOffset recordedAt)
    {
        EnsureInProgress();
        if (setNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(setNumber));
        if (load < 0 || load > MaximumLoad)
            throw new ArgumentOutOfRangeException(nameof(load));
        if (repetitions <= 0)
            throw new ArgumentOutOfRangeException(nameof(repetitions));
        if (observation?.Length > 500)
            throw new ArgumentException("A observação deve ter no máximo 500 caracteres.", nameof(observation));

        var exercise = exercises.SingleOrDefault(item => item.Id == executionExerciseId)
            ?? throw new InvalidOperationException("O exercício não pertence à execução.");
        exercise.RecordSet(setNumber, load, repetitions, observation, recordedAt);
    }

    /// <summary>Exclui uma série registrada; retorna falso quando ela não existe.</summary>
    public bool RemoveSet(int executionExerciseId, int setNumber)
    {
        EnsureInProgress();
        return exercises.SingleOrDefault(item => item.Id == executionExerciseId)?.RemoveSet(setNumber) ?? false;
    }

    public void Finish(DateTimeOffset finishedAt)
    {
        EnsureInProgress();
        if (finishedAt < StartedAt)
            throw new ArgumentOutOfRangeException(nameof(finishedAt));

        FinishedAt = finishedAt.ToUniversalTime();
        Status = WorkoutExecutionStatus.Completed;
    }

    private void EnsureInProgress()
    {
        if (Status != WorkoutExecutionStatus.InProgress)
            throw new InvalidOperationException("A execução já foi finalizada.");
    }
}
