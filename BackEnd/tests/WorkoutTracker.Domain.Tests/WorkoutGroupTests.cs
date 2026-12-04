using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class WorkoutGroupTests
{
    [Fact]
    public void CreateAndUpdate_EnforceRequiredFieldsAndLimits()
    {
        var user = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => WorkoutGroup.Create(Guid.Empty, "Nome", null));
        Assert.Throws<ArgumentException>(() => WorkoutGroup.Create(user, "  ", null));
        Assert.Throws<ArgumentException>(() => WorkoutGroup.Create(user, new string('a', 101), null));
        Assert.Throws<ArgumentException>(() => WorkoutGroup.Create(user, "Nome", new string('a', 501)));
        var group = WorkoutGroup.Create(user, new string('a', 100), new string('b', 500));
        Assert.True(group.IsActive);
        Assert.False(group.IsCurrent);
        Assert.Throws<ArgumentException>(() => group.Update("", null));
        Assert.Equal(100, group.Name.Length);
    }

    [Fact]
    public void Deactivation_ClearsSelectionAndInactiveGroupCannotBeSelected()
    {
        var group = WorkoutGroup.Create(Guid.NewGuid(), "Treino", null);
        group.Select();
        group.SetActive(false);
        Assert.False(group.IsCurrent);
        Assert.Throws<InvalidOperationException>(group.Select);
        group.SetActive(true);
        Assert.False(group.IsCurrent);
        group.Select();
        Assert.True(group.IsCurrent);
    }
}
