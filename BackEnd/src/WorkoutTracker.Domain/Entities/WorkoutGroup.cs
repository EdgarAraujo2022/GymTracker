namespace WorkoutTracker.Domain.Entities;

public sealed class WorkoutGroup
{
    private WorkoutGroup() { }

    private WorkoutGroup(Guid userId, string name, string? description)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("Um usuário é obrigatório.", nameof(userId));

        UserId = userId;
        Update(name, description);
        IsActive = true;
    }

    public int Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsCurrent { get; private set; }
    public int CurrentCycleNumber { get; private set; } = 1;

    public static WorkoutGroup Create(Guid userId, string name, string? description) =>
        new(userId, name, description);

    public void Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            throw new ArgumentException("O nome é obrigatório e deve ter no máximo 100 caracteres.", nameof(name));
        if (description?.Length > 500)
            throw new ArgumentException("A descrição deve ter no máximo 500 caracteres.", nameof(description));

        Name = name.Trim();
        Description = description;
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        if (!active)
            IsCurrent = false;
    }

    public void Select()
    {
        if (!IsActive)
            throw new InvalidOperationException("Um grupo inativo não pode ser selecionado.");
        IsCurrent = true;
    }

    public void ClearSelection() => IsCurrent = false;

    /// <summary>Volta a contagem ao primeiro ciclo.</summary>
    public void ResetCycle()
    {
        if (!IsActive)
            throw new InvalidOperationException("Um grupo inativo não pode reiniciar o ciclo.");
        CurrentCycleNumber = 1;
    }

    public void AdvanceCycle()
    {
        if (!IsActive)
            throw new InvalidOperationException("Um grupo inativo não pode avançar o ciclo.");
        CurrentCycleNumber = checked(CurrentCycleNumber + 1);
    }
}
