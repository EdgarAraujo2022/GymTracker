using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.WorkoutGroups;

/// <summary>Dados de um grupo de treino do usuário autenticado.</summary>
public sealed record WorkoutGroupResponse(int Id, string Name, string? Description, bool IsActive, bool IsCurrent);

public interface IWorkoutGroupUseCases
{
    Task<IReadOnlyList<WorkoutGroupResponse>> ListAsync(CancellationToken cancellationToken);
    Task<WorkoutGroupResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<WorkoutGroupResponse> CreateAsync(string name, string? description, CancellationToken cancellationToken);
    Task<WorkoutGroupResponse?> UpdateAsync(int id, string name, string? description, CancellationToken cancellationToken);
    Task<WorkoutGroupResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken);
    Task<SelectionResult> SelectAsync(int id, CancellationToken cancellationToken);
}

public enum SelectionStatus { Selected, NotFound, Inactive }
public sealed record SelectionResult(SelectionStatus Status, WorkoutGroupResponse? Group);

public sealed class WorkoutGroupService(IWorkoutGroupRepository repository, ICurrentUser currentUser) : IWorkoutGroupUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<IReadOnlyList<WorkoutGroupResponse>> ListAsync(CancellationToken cancellationToken) =>
        (await repository.ListAsync(UserId, cancellationToken)).Select(Map).ToList();

    public async Task<WorkoutGroupResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var group = await repository.FindAsync(UserId, id, cancellationToken);
        return group is null ? null : Map(group);
    }

    public Task<WorkoutGroupResponse> CreateAsync(string name, string? description, CancellationToken cancellationToken)
    {
        var userId = UserId;
        var group = WorkoutGroup.Create(userId, name, description);
        return repository.WithUserLockAsync(userId, async () =>
        {
            if (!await repository.AnyAsync(userId, cancellationToken))
                group.Select();
            repository.Add(group);
            await repository.SaveAsync(cancellationToken);
            return Map(group);
        }, cancellationToken);
    }

    public Task<WorkoutGroupResponse?> UpdateAsync(int id, string name, string? description, CancellationToken cancellationToken) =>
        MutateAsync(id, group => group.Update(name, description), cancellationToken);

    public Task<WorkoutGroupResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken) =>
        MutateAsync(id, group => group.SetActive(active), cancellationToken);

    private Task<WorkoutGroupResponse?> MutateAsync(int id, Action<WorkoutGroup> change, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithUserLockAsync(userId, async () =>
        {
            var group = await repository.FindAsync(userId, id, cancellationToken);
            if (group is null) return null;
            change(group);
            await repository.SaveAsync(cancellationToken);
            return Map(group);
        }, cancellationToken);
    }

    public Task<SelectionResult> SelectAsync(int id, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithUserLockAsync(userId, async () =>
        {
            var group = await repository.FindAsync(userId, id, cancellationToken);
            if (group is null) return new SelectionResult(SelectionStatus.NotFound, null);
            if (!group.IsActive) return new SelectionResult(SelectionStatus.Inactive, null);
            var current = await repository.FindCurrentAsync(userId, cancellationToken);
            if (current is not null && current.Id != group.Id)
            {
                current.ClearSelection();
                await repository.SaveAsync(cancellationToken);
            }
            group.Select();
            await repository.SaveAsync(cancellationToken);
            return new SelectionResult(SelectionStatus.Selected, Map(group));
        }, cancellationToken);
    }

    private static WorkoutGroupResponse Map(WorkoutGroup group) =>
        new(group.Id, group.Name, group.Description, group.IsActive, group.IsCurrent);
}
