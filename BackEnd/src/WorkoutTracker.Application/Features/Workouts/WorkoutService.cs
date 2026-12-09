using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.Workouts;

public sealed record WorkoutExerciseInput(
    int ExerciseId,
    int Order,
    int Sets,
    string Repetitions,
    int RestSeconds,
    string? Observation,
    decimal? SuggestedWeight);

/// <summary>Treino e configurações dos exercícios associados.</summary>
public sealed record WorkoutResponse(
    int Id,
    int WorkoutGroupId,
    string WorkoutGroupName,
    string Name,
    string? Description,
    int Order,
    bool IsActive,
    IReadOnlyList<WorkoutExerciseResponse> Exercises);

/// <summary>Configuração planejada de um exercício no treino.</summary>
public sealed record WorkoutExerciseResponse(
    int Id,
    int ExerciseId,
    string ExerciseName,
    string? ExerciseDescription,
    string? ImageReference,
    int Order,
    int Sets,
    string Repetitions,
    int RestSeconds,
    string? Observation,
    decimal? SuggestedWeight);

public enum WorkoutCreateStatus
{
    Created, NotFound, InactiveWorkoutGroup, InvalidExercise, InactiveExercise, InvalidConfiguration
}
public sealed record WorkoutCreateResult(WorkoutCreateStatus Status, WorkoutResponse? Workout);

public enum WorkoutWriteStatus { Updated, NotFound, InactiveExercise, DuplicateExercise, DuplicateOrder }
public sealed record WorkoutWriteResult(WorkoutWriteStatus Status, WorkoutResponse? Workout);

public interface IWorkoutUseCases
{
    Task<IReadOnlyList<WorkoutResponse>> ListAsync(
        int? workoutGroupId, bool includeInactive, CancellationToken cancellationToken);
    Task<WorkoutResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<WorkoutCreateResult> CreateAsync(
        int workoutGroupId,
        string name,
        string? description,
        int order,
        IReadOnlyList<WorkoutExerciseInput> exercises,
        CancellationToken cancellationToken);
    Task<WorkoutWriteResult> UpdateAsync(
        int id, string name, string? description, int order, CancellationToken cancellationToken);
    Task<WorkoutWriteResult> SetActiveAsync(int id, bool active, CancellationToken cancellationToken);
    Task<WorkoutWriteResult> AddExerciseAsync(
        int id, WorkoutExerciseInput exercise, CancellationToken cancellationToken);
    Task<WorkoutWriteResult> UpdateExerciseAsync(
        int id, int workoutExerciseId, int order, int sets, string repetitions, int restSeconds,
        string? observation, decimal? suggestedWeight, CancellationToken cancellationToken);
    Task<WorkoutWriteResult> RemoveExerciseAsync(
        int id, int workoutExerciseId, CancellationToken cancellationToken);
}

public sealed class WorkoutService(IWorkoutRepository repository, ICurrentUser currentUser) : IWorkoutUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<IReadOnlyList<WorkoutResponse>> ListAsync(
        int? workoutGroupId, bool includeInactive, CancellationToken cancellationToken) =>
        (await repository.ListAsync(UserId, workoutGroupId, includeInactive, cancellationToken)).Select(Map).ToList();

    public async Task<WorkoutResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var workout = await repository.FindAsync(UserId, id, cancellationToken);
        return workout is null ? null : Map(workout);
    }

    public Task<WorkoutCreateResult> CreateAsync(
        int workoutGroupId,
        string name,
        string? description,
        int order,
        IReadOnlyList<WorkoutExerciseInput> exercises,
        CancellationToken cancellationToken)
    {
        var userId = UserId;
        if (exercises.Select(item => item.ExerciseId).Distinct().Count() != exercises.Count)
            return Task.FromResult(new WorkoutCreateResult(WorkoutCreateStatus.InvalidConfiguration, null));
        if (exercises.Select(item => item.Order).Distinct().Count() != exercises.Count)
            return Task.FromResult(new WorkoutCreateResult(WorkoutCreateStatus.InvalidConfiguration, null));

        return repository.WithGroupLockAsync(userId, workoutGroupId, async group =>
        {
            if (group is null) return new(WorkoutCreateStatus.NotFound, null);
            if (!group.IsActive) return new(WorkoutCreateStatus.InactiveWorkoutGroup, null);

            var exerciseIds = exercises.Select(item => item.ExerciseId).ToArray();
            var found = await repository.FindExercisesAsync(userId, exerciseIds, cancellationToken);
            if (found.Count != exerciseIds.Length)
                return new(WorkoutCreateStatus.InvalidExercise, null);
            if (found.Any(exercise => !exercise.IsActive))
                return new(WorkoutCreateStatus.InactiveExercise, null);

            var exercisesById = found.ToDictionary(exercise => exercise.Id);
            var planned = exercises.Select(item =>
            {
                var exercise = exercisesById[item.ExerciseId];
                return WorkoutExercise.Create(
                    exercise,
                    item.Order,
                    item.Sets,
                    item.Repetitions,
                    item.RestSeconds,
                    item.Observation,
                    item.SuggestedWeight);
            }).ToArray();

            var workout = Workout.Create(group, name, description, order, planned);
            repository.Add(workout);
            await repository.SaveAsync(cancellationToken);
            return new WorkoutCreateResult(WorkoutCreateStatus.Created, Map(workout));
        }, cancellationToken);
    }

    public Task<WorkoutWriteResult> UpdateAsync(
        int id, string name, string? description, int order, CancellationToken cancellationToken) =>
        MutateAsync(id, workout =>
        {
            workout.Update(name, description, order);
            return Task.FromResult(WorkoutWriteStatus.Updated);
        }, cancellationToken);

    public Task<WorkoutWriteResult> SetActiveAsync(int id, bool active, CancellationToken cancellationToken) =>
        MutateAsync(id, workout =>
        {
            workout.SetActive(active);
            return Task.FromResult(WorkoutWriteStatus.Updated);
        }, cancellationToken);

    public Task<WorkoutWriteResult> AddExerciseAsync(
        int id, WorkoutExerciseInput input, CancellationToken cancellationToken) =>
        MutateAsync(id, async workout =>
        {
            var found = await repository.FindExercisesAsync(UserId, [input.ExerciseId], cancellationToken);
            var exercise = found.SingleOrDefault();
            if (exercise is null) return WorkoutWriteStatus.NotFound;
            if (!exercise.IsActive) return WorkoutWriteStatus.InactiveExercise;
            if (workout.Exercises.Any(item => !item.IsRemoved && item.ExerciseId == input.ExerciseId))
                return WorkoutWriteStatus.DuplicateExercise;
            if (workout.Exercises.Any(item => !item.IsRemoved && item.Order == input.Order))
                return WorkoutWriteStatus.DuplicateOrder;

            workout.AddExercise(WorkoutExercise.Create(
                exercise, input.Order, input.Sets, input.Repetitions, input.RestSeconds, input.Observation,
                input.SuggestedWeight));
            return WorkoutWriteStatus.Updated;
        }, cancellationToken);

    public Task<WorkoutWriteResult> UpdateExerciseAsync(
        int id, int workoutExerciseId, int order, int sets, string repetitions, int restSeconds,
        string? observation, decimal? suggestedWeight, CancellationToken cancellationToken) =>
        MutateAsync(id, workout =>
        {
            if (!workout.Exercises.Any(item => !item.IsRemoved && item.Id == workoutExerciseId))
                return Task.FromResult(WorkoutWriteStatus.NotFound);
            if (workout.Exercises.Any(item => !item.IsRemoved && item.Id != workoutExerciseId && item.Order == order))
                return Task.FromResult(WorkoutWriteStatus.DuplicateOrder);

            workout.UpdateExercise(workoutExerciseId, order, sets, repetitions, restSeconds, observation, suggestedWeight);
            return Task.FromResult(WorkoutWriteStatus.Updated);
        }, cancellationToken);

    public Task<WorkoutWriteResult> RemoveExerciseAsync(
        int id, int workoutExerciseId, CancellationToken cancellationToken) =>
        MutateAsync(id, workout =>
        {
            if (!workout.Exercises.Any(item => !item.IsRemoved && item.Id == workoutExerciseId))
                return Task.FromResult(WorkoutWriteStatus.NotFound);
            workout.RemoveExercise(workoutExerciseId);
            return Task.FromResult(WorkoutWriteStatus.Updated);
        }, cancellationToken);

    private Task<WorkoutWriteResult> MutateAsync(
        int id, Func<Workout, Task<WorkoutWriteStatus>> change, CancellationToken cancellationToken) =>
        repository.WithWorkoutLockAsync<WorkoutWriteResult>(UserId, id, async workout =>
        {
            if (workout is null) return new(WorkoutWriteStatus.NotFound, null);
            var status = await change(workout);
            if (status != WorkoutWriteStatus.Updated) return new(status, null);
            await repository.SaveAsync(cancellationToken);
            return new(WorkoutWriteStatus.Updated, Map(workout));
        }, cancellationToken);

    private static WorkoutResponse Map(Workout workout) =>
        new(
            workout.Id,
            workout.WorkoutGroupId,
            workout.WorkoutGroup.Name,
            workout.Name,
            workout.Description,
            workout.Order,
            workout.IsActive,
            workout.Exercises.Where(item => !item.IsRemoved).OrderBy(item => item.Order)
                .Select(item => new WorkoutExerciseResponse(
                    item.Id, item.ExerciseId, item.Exercise.Name,
                    item.Exercise.Description, item.Exercise.ImageReference, item.Order,
                    item.Sets, item.Repetitions, item.RestSeconds, item.Observation, item.SuggestedWeight))
                .ToList());
}
