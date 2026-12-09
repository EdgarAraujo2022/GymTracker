using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.MuscleGroups;

/// <summary>Dados de um grupo muscular do usuário autenticado.</summary>
public sealed record MuscleGroupResponse(int Id, string Name, string? Description, bool IsActive, string? ImageReference, bool IsDefault);

public interface IMuscleGroupUseCases
{
    Task<IReadOnlyList<MuscleGroupResponse>> ListAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<MuscleGroupResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<MuscleGroupResponse> CreateAsync(string name, string? description, CancellationToken cancellationToken);
    Task<MuscleGroupResponse?> UpdateAsync(int id, string name, string? description, CancellationToken cancellationToken);
    Task<MuscleGroupResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken);
}

public sealed class MuscleGroupService(IMuscleGroupRepository repository, ICurrentUser currentUser) : IMuscleGroupUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<IReadOnlyList<MuscleGroupResponse>> ListAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await repository.ListAsync(UserId, includeInactive, cancellationToken)).Select(Map).ToList();

    public async Task<MuscleGroupResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var group = await repository.FindAsync(UserId, id, cancellationToken);
        return group is null ? null : Map(group);
    }

    public async Task<MuscleGroupResponse> CreateAsync(string name, string? description, CancellationToken cancellationToken)
    {
        var group = MuscleGroup.Create(UserId, name, description);
        repository.Add(group);
        await repository.SaveAsync(cancellationToken);
        return Map(group);
    }

    public Task<MuscleGroupResponse?> UpdateAsync(int id, string name, string? description, CancellationToken cancellationToken) =>
        MutateAsync(id, group => group.Update(name, description), cancellationToken);

    public Task<MuscleGroupResponse?> SetActiveAsync(int id, bool active, CancellationToken cancellationToken) =>
        MutateAsync(id, group => group.SetActive(active), cancellationToken);

    private async Task<MuscleGroupResponse?> MutateAsync(int id, Action<MuscleGroup> change, CancellationToken cancellationToken)
    {
        var group = await repository.FindAsync(UserId, id, cancellationToken);
        if (group is null || group.UserId != UserId) return null;
        change(group);
        await repository.SaveAsync(cancellationToken);
        return Map(group);
    }

    private static MuscleGroupResponse Map(MuscleGroup group) =>
        new(group.Id, group.Name, group.Description, group.IsActive, group.ImageReference, group.UserId is null);
}
