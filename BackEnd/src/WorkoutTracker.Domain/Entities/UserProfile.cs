namespace WorkoutTracker.Domain.Entities;

public sealed class UserProfile
{
    private UserProfile(Guid id, string name, DateTimeOffset createdAt)
    {
        Id = id;
        Name = NormalizeName(name);
        CreatedAt = createdAt;
        IsActive = true;
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public bool IsActive { get; private set; }

    public static UserProfile Create(Guid id, string name, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A user identifier is required.", nameof(id));
        }

        return new UserProfile(id, name, createdAt);
    }

    public void UpdateName(string name, DateTimeOffset updatedAt)
    {
        Name = NormalizeName(name);
        UpdatedAt = updatedAt;
    }

    public void Deactivate() => IsActive = false;

    private static string NormalizeName(string name)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("A name is required.", nameof(name));
        }

        return normalized;
    }
}