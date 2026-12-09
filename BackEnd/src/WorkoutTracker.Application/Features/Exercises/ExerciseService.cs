using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.Exercises;

/// <summary>Dados de um exercício e de seu grupo muscular.</summary>
public sealed record ExerciseResponse(
    int Id, int MuscleGroupId, string MuscleGroupName, string Name, string? Description, bool IsActive, string? ImageReference, bool IsDefault);

public enum ExerciseWriteStatus { Succeeded, NotFound, InactiveMuscleGroup }
public sealed record ExerciseWriteResult(ExerciseWriteStatus Status, ExerciseResponse? Exercise);

public interface IExerciseUseCases
{
    Task<IReadOnlyList<ExerciseResponse>> ListAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<ExerciseResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<ExerciseWriteResult> CreateAsync(int muscleGroupId, string name, string? description, CancellationToken cancellationToken);
    Task<ExerciseWriteResult> UpdateAsync(int id, int muscleGroupId, string name, string? description, CancellationToken cancellationToken);
    Task<ExerciseResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken);
    Task<ExerciseResponse?> SetImageAsync(int id, string? reference, CancellationToken cancellationToken);
}

public sealed class ExerciseService(IExerciseRepository repository, ICurrentUser currentUser) : IExerciseUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<IReadOnlyList<ExerciseResponse>> ListAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await repository.ListAsync(UserId, includeInactive, cancellationToken))
            .Select(exercise => Map(exercise, exercise.MuscleGroup.Name)).ToList();

    public async Task<ExerciseResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var exercise = await repository.FindAsync(UserId, id, cancellationToken);
        return exercise is null ? null : Map(exercise, exercise.MuscleGroup.Name);
    }

    public Task<ExerciseWriteResult> CreateAsync(int muscleGroupId, string name, string? description, CancellationToken cancellationToken)
    {
        var userId = UserId;
        var exercise = Exercise.Create(userId, muscleGroupId, name, description);
        return repository.WithMuscleGroupLockAsync<ExerciseWriteResult>(userId, muscleGroupId, async group =>
        {
            if (group is null) return new(ExerciseWriteStatus.NotFound, null);
            if (!group.IsActive) return new(ExerciseWriteStatus.InactiveMuscleGroup, null);
            repository.Add(exercise);
            await repository.SaveAsync(cancellationToken);
            return new(ExerciseWriteStatus.Succeeded, Map(exercise, group.Name));
        }, cancellationToken);
    }

    public async Task<ExerciseWriteResult> UpdateAsync(int id, int muscleGroupId, string name, string? description, CancellationToken cancellationToken)
    {
        var userId = UserId;
        var exercise = await repository.FindAsync(userId, id, cancellationToken);
        if (exercise is null || exercise.UserId != userId) return new(ExerciseWriteStatus.NotFound, null);

        return await repository.WithMuscleGroupLockAsync<ExerciseWriteResult>(userId, muscleGroupId, async group =>
        {
            if (group is null) return new(ExerciseWriteStatus.NotFound, null);
            if (!group.IsActive) return new(ExerciseWriteStatus.InactiveMuscleGroup, null);
            exercise.Update(muscleGroupId, name, description);
            await repository.SaveAsync(cancellationToken);
            return new(ExerciseWriteStatus.Succeeded, Map(exercise, group.Name));
        }, cancellationToken);
    }

    public async Task<ExerciseResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken)
    {
        var exercise = await repository.FindAsync(UserId, id, cancellationToken);
        if (exercise is null || exercise.UserId != UserId) return null;
        exercise.SetActive(active);
        await repository.SaveAsync(cancellationToken);
        return Map(exercise, exercise.MuscleGroup.Name);
    }

    public async Task<ExerciseResponse?> SetImageAsync(int id, string? reference, CancellationToken cancellationToken)
    {
        var exercise = await repository.FindAsync(UserId, id, cancellationToken);
        if (exercise is null || exercise.UserId != UserId) return null;
        exercise.SetImageReference(reference);
        await repository.SaveAsync(cancellationToken);
        return Map(exercise, exercise.MuscleGroup.Name);
    }

    private static ExerciseResponse Map(Exercise exercise, string groupName) =>
        new(exercise.Id, exercise.MuscleGroupId, groupName, exercise.Name, exercise.Description, exercise.IsActive, exercise.ImageReference, exercise.UserId is null);
}
