using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class MuscleGroupTests
{
    [Fact]
    public void CreateAndUpdate_EnforceRequiredFieldsAndLimits()
    {
        var user = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => MuscleGroup.Create(Guid.Empty, "Peito", null));
        Assert.Throws<ArgumentException>(() => MuscleGroup.Create(user, " ", null));
        Assert.Throws<ArgumentException>(() => MuscleGroup.Create(user, new string('a', 101), null));
        Assert.Throws<ArgumentException>(() => MuscleGroup.Create(user, "Peito", new string('a', 501)));
        var group = MuscleGroup.Create(user, new string('a', 100), new string('b', 500));
        Assert.True(group.IsActive);
        Assert.Null(group.ImageReference);
        Assert.Throws<ArgumentException>(() => group.Update("Alterado", new string('a', 501)));
        Assert.Equal(100, group.Name.Length);
        group.Update(" Costas ", null);
        Assert.Equal("Costas", group.Name);
        group.SetActive(false);
        Assert.False(group.IsActive);
        group.SetActive(true);
        Assert.True(group.IsActive);
    }
}
