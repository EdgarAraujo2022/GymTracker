using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class ExerciseTests
{
    [Fact]
    public void CreateAndUpdate_EnforceRequiredFieldsAndLimits()
    {
        var userId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => Exercise.Create(Guid.Empty, 1, "Supino", null));
        Assert.Throws<ArgumentException>(() => Exercise.Create(userId, 0, "Supino", null));
        Assert.Throws<ArgumentException>(() => Exercise.Create(userId, 1, " ", null));
        Assert.Throws<ArgumentException>(() => Exercise.Create(userId, 1, new string('a', 101), null));
        Assert.Throws<ArgumentException>(() => Exercise.Create(userId, 1, "Supino", new string('a', 501)));
        var exercise = Exercise.Create(userId, 1, new string('a', 100), new string('b', 500));
        Assert.Equal(userId, exercise.UserId);
        Assert.True(exercise.IsActive);
        Assert.Null(exercise.ImageReference);
        Assert.Throws<ArgumentException>(() => exercise.Update(2, "Novo", new string('b', 501)));
        Assert.Equal(1, exercise.MuscleGroupId);
        exercise.Update(2, " Remada ", null);
        Assert.Equal("Remada", exercise.Name);
        Assert.Equal(2, exercise.MuscleGroupId);
        exercise.SetActive(false);
        Assert.False(exercise.IsActive);
        exercise.SetActive(true);
        Assert.True(exercise.IsActive);
    }
}
