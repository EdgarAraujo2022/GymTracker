namespace WorkoutTracker.Domain.Entities;

public sealed class Workout
{
    private readonly List<WorkoutExercise> exercises = [];

    private Workout() { }

    private Workout(WorkoutGroup workoutGroup, string name, string? description, int order)
    {
        Update(name, description, order);
        WorkoutGroup = workoutGroup;
        WorkoutGroupId = workoutGroup.Id;
        IsActive = true;
    }

    public int Id { get; private set; }
    public int WorkoutGroupId { get; private set; }
    public WorkoutGroup WorkoutGroup { get; private set; } = null!;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Order { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<WorkoutExercise> Exercises => exercises;

    public static Workout Create(
        WorkoutGroup workoutGroup,
        string name,
        string? description,
        int order,
        IEnumerable<WorkoutExercise> exercises)
    {
        ArgumentNullException.ThrowIfNull(workoutGroup);

        var workout = new Workout(workoutGroup, name, description, order);
        workout.SetExercises(exercises);
        return workout;
    }

    public void Update(string name, string? description, int order)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            throw new ArgumentException("O nome é obrigatório e deve ter no máximo 100 caracteres.", nameof(name));
        if (description?.Length > 500)
            throw new ArgumentException("A descrição deve ter no máximo 500 caracteres.", nameof(description));
        if (order <= 0)
            throw new ArgumentOutOfRangeException(nameof(order));

        Name = name.Trim();
        Description = description;
        Order = order;
    }

    public void SetActive(bool active) => IsActive = active;

    public void AddExercise(WorkoutExercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        if (exercise.IsRemoved)
            throw new InvalidOperationException("O exercício foi removido do treino.");
        if (!exercise.Exercise.IsActive)
            throw new InvalidOperationException("O exercício está inativo.");
        EnsureAvailablePosition(exercise.ExerciseId, exercise.Order);
        exercises.Add(exercise);
    }

    public void UpdateExercise(
        int workoutExerciseId, int order, int sets, string repetitions, int restSeconds, string? observation,
        decimal? suggestedWeight = null)
    {
        var exercise = FindExercise(workoutExerciseId);
        EnsureAvailablePosition(exercise.ExerciseId, order, exercise);
        exercise.Update(order, sets, repetitions, restSeconds, observation, suggestedWeight);
    }

    public void RemoveExercise(int workoutExerciseId) => FindExercise(workoutExerciseId).Remove();

    private WorkoutExercise FindExercise(int id) =>
        exercises.SingleOrDefault(item => item.Id == id && !item.IsRemoved)
            ?? throw new InvalidOperationException("O exercício não pertence à composição atual do treino.");

    private void EnsureAvailablePosition(int exerciseId, int order, WorkoutExercise? current = null)
    {
        if (exercises.Any(item => !item.IsRemoved && item != current && item.ExerciseId == exerciseId))
            throw new InvalidOperationException("O exercício já foi adicionado ao treino.");
        if (exercises.Any(item => !item.IsRemoved && item != current && item.Order == order))
            throw new InvalidOperationException("A ordem dos exercícios não pode se repetir.");
    }

    private void SetExercises(IEnumerable<WorkoutExercise> values)
    {
        var items = values.ToList();
        if (items.Select(item => item.ExerciseId).Distinct().Count() != items.Count)
            throw new ArgumentException("O mesmo exercício não pode ser associado mais de uma vez.", nameof(values));
        if (items.Select(item => item.Order).Distinct().Count() != items.Count)
            throw new ArgumentException("A ordem dos exercícios não pode se repetir.", nameof(values));
        exercises.AddRange(items);
    }
}
