using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class UserProfileTests
{
    [Fact]
    public void Create_RequiresNonEmptyName()
    {
        Assert.Throws<ArgumentException>(() => UserProfile.Create(Guid.NewGuid(), "  ", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void UpdateName_TrimsNameAndUpdatesTimestamp()
    {
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        var profile = UserProfile.Create(Guid.NewGuid(), "Ada", createdAt);
        var updatedAt = DateTimeOffset.UtcNow;

        profile.UpdateName("  Ada Lovelace  ", updatedAt);

        Assert.Equal("Ada Lovelace", profile.Name);
        Assert.Equal(updatedAt, profile.UpdatedAt);
    }
}
