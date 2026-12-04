namespace WorkoutTracker.Domain.Entities;

public sealed class Exercise
{
    private Exercise() { }

    private Exercise(int muscleGroupId, string name, string? description)
    {
        Update(muscleGroupId, name, description);
        IsActive = true;
    }

    public int Id { get; private set; }
    public int MuscleGroupId { get; private set; }
    public MuscleGroup MuscleGroup { get; private set; } = null!;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public string? ImageReference { get; private set; }

    public static Exercise Create(int muscleGroupId, string name, string? description) =>
        new(muscleGroupId, name, description);

    public void Update(int muscleGroupId, string name, string? description)
    {
        if (muscleGroupId <= 0)
            throw new ArgumentException("Um grupo muscular é obrigatório.", nameof(muscleGroupId));
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            throw new ArgumentException("O nome é obrigatório e deve ter no máximo 100 caracteres.", nameof(name));
        if (description?.Length > 500)
            throw new ArgumentException("A descrição deve ter no máximo 500 caracteres.", nameof(description));

        MuscleGroupId = muscleGroupId;
        Name = name.Trim();
        Description = description;
    }

    public void SetActive(bool active) => IsActive = active;
}
