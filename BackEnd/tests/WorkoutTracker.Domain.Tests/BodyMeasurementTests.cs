using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Domain.Tests;

public sealed class BodyMeasurementTests
{
    private static readonly BodyMeasurementValues Empty = new(null, null, null, null, null, null, null, null);
    private static readonly DateOnly Date = new(2026, 12, 15);

    [Fact]
    public void Create_KeepsEachValueInItsOwnField()
    {
        var user = Guid.NewGuid();
        var measurement = BodyMeasurement.Create(user, Date, new(80.55m, 39, 104, 88, 101, 59, 37, 38));

        Assert.Equal(user, measurement.UserId);
        Assert.Equal(Date, measurement.MeasuredOn);
        Assert.Equal(80.55m, measurement.WeightKg);
        Assert.Equal(39, measurement.NeckCm);
        Assert.Equal(104, measurement.ChestCm);
        Assert.Equal(88, measurement.AbdomenCm);
        Assert.Equal(101, measurement.HipsCm);
        Assert.Equal(59, measurement.ThighCm);
        Assert.Equal(37, measurement.BicepsCm);
        Assert.Equal(38, measurement.CalfCm);
    }

    [Fact]
    public void Update_ReplacesDateAndClearsOmittedValues()
    {
        var measurement = BodyMeasurement.Create(Guid.NewGuid(), Date, Empty with { WeightKg = 80, NeckCm = 39 });
        measurement.Update(Date.AddDays(-1), Empty with { WeightKg = 79.5m });

        Assert.Equal(Date.AddDays(-1), measurement.MeasuredOn);
        Assert.Equal(79.5m, measurement.WeightKg);
        Assert.Null(measurement.NeckCm);
    }

    [Theory]
    [InlineData("0.01", true)]
    [InlineData("999.99", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1000", false)]
    [InlineData("80.123", false)]
    public void Values_EnforceRangeAndPrecision(string text, bool valid)
    {
        var value = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(valid, (Empty with { WeightKg = value }).AreValid);
        Assert.Equal(valid, (Empty with { WeightKg = 80, CalfCm = value }).AreValid);
    }

    private static readonly BodyComposition Exam = new() { ExamType = BodyExamType.InBodyMyNutri, BodyFatPercent = 24.4m };

    [Fact]
    public void Composition_IsStoredAndRemovedWithTheMeasurement()
    {
        var measurement = BodyMeasurement.Create(Guid.NewGuid(), Date, Empty with { WeightKg = 97.4m, Composition = Exam });
        Assert.Equal(Exam, measurement.Composition);
        measurement.Update(Date, Empty with { WeightKg = 97.4m });
        Assert.Null(measurement.Composition);
    }

    [Fact]
    public void Composition_RequiresWeightAndValidValues()
    {
        bool Valid(BodyComposition exam) => (Empty with { WeightKg = 97.4m, Composition = exam }).AreValid;

        Assert.True(Valid(Exam));
        Assert.True(Valid(Exam with { VisceralFatLevel = 10, BasalMetabolicRateKcal = 1961, Score = 83 }));
        Assert.False((Empty with { NeckCm = 39, Composition = Exam }).AreValid);
        Assert.False(Valid(Exam with { BodyFatPercent = null }));
        Assert.False(Valid(Exam with { BodyFatPercent = 100.01m }));
        Assert.False(Valid(Exam with { LeanTrunkKg = 0 }));
        Assert.False(Valid(Exam with { BodyFatKg = 23.705m }));
        Assert.False(Valid(Exam with { VisceralFatLevel = 0 }));
        Assert.False(Valid(Exam with { BasalMetabolicRateKcal = 10000 }));
        Assert.False(Valid(Exam with { Score = -1 }));
        Assert.False(Valid(Exam with { ExamType = (BodyExamType)99 }));
    }

    [Fact]
    public void Create_RejectsMissingValuesAndOwner()
    {
        Assert.Throws<ArgumentException>(() => BodyMeasurement.Create(Guid.NewGuid(), Date, Empty));
        Assert.Throws<ArgumentException>(() => BodyMeasurement.Create(Guid.Empty, Date, Empty with { WeightKg = 80 }));
    }
}
