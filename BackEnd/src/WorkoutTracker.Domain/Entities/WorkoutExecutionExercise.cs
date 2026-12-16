namespace WorkoutTracker.Domain.Entities;

public sealed class WorkoutExecutionExercise
{
    private readonly List<WorkoutExecutionSet> sets = [];

    private WorkoutExecutionExercise() { }

    private WorkoutExecutionExercise(WorkoutExercise planned)
    {
        WorkoutExerciseId = planned.Id;
        ExerciseId = planned.ExerciseId;
        Order = planned.Order;
        PlannedSets = planned.Sets;
        PlannedRepetitions = planned.Repetitions;
        PlannedRestSeconds = planned.RestSeconds;
        PlannedObservation = planned.Observation;
        PlannedWeight = planned.SuggestedWeight;
        ExerciseNameSnapshot = planned.Exercise.Name;
        ExerciseDescriptionSnapshot = planned.Exercise.Description;
        ImageReferenceSnapshot = planned.Exercise.ImageReference;
    }

    public int Id { get; private set; }
    public int WorkoutExecutionId { get; private set; }
    public WorkoutExecution WorkoutExecution { get; private set; } = null!;
    public int WorkoutExerciseId { get; private set; }
    public int ExerciseId { get; private set; }
    public Exercise Exercise { get; private set; } = null!;
    public int Order { get; private set; }
    public int PlannedSets { get; private set; }
    public string PlannedRepetitions { get; private set; } = string.Empty;
    public int PlannedRestSeconds { get; private set; }
    public string? PlannedObservation { get; private set; }
    public decimal? PlannedWeight { get; private set; }
    public string ExerciseNameSnapshot { get; private set; } = string.Empty;
    public string? ExerciseDescriptionSnapshot { get; private set; }
    public string? ImageReferenceSnapshot { get; private set; }
    public IReadOnlyCollection<WorkoutExecutionSet> Sets => sets;

    internal static WorkoutExecutionExercise Create(WorkoutExercise planned) => new(planned);

    internal bool RemoveSet(int number) => sets.RemoveAll(item => item.Number == number) > 0;

    internal void RecordSet(
        int number,
        decimal load,
        int repetitions,
        string? observation,
        DateTimeOffset recordedAt)
    {
        var existing = sets.SingleOrDefault(item => item.Number == number);
        if (existing is null)
            sets.Add(WorkoutExecutionSet.Create(number, load, repetitions, observation, recordedAt));
        else
            existing.Update(load, repetitions, observation, recordedAt);
    }
}
