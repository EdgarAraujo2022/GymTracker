namespace WorkoutTracker.Domain.Entities;

/// <summary>Modelo do exame. É persistido pelo nome: não renomeie valores existentes.</summary>
public enum BodyExamType { InBodyMyNutri }

/// <summary>Dados de um exame de bioimpedância; nulo significa não informado.</summary>
public sealed record BodyComposition
{
    public required BodyExamType ExamType { get; init; }
    public decimal? SkeletalMuscleKg { get; init; }
    public decimal? BodyFatKg { get; init; }
    public decimal? BodyFatPercent { get; init; }
    public int? VisceralFatLevel { get; init; }
    public decimal? BodyWaterL { get; init; }
    public int? BasalMetabolicRateKcal { get; init; }
    public int? Score { get; init; }
    public decimal? LeanRightArmKg { get; init; }
    public decimal? LeanLeftArmKg { get; init; }
    public decimal? LeanTrunkKg { get; init; }
    public decimal? LeanRightLegKg { get; init; }
    public decimal? LeanLeftLegKg { get; init; }

    private decimal?[] Amounts =>
        [SkeletalMuscleKg, BodyFatKg, BodyFatPercent, BodyWaterL, LeanRightArmKg, LeanLeftArmKg, LeanTrunkKg, LeanRightLegKg, LeanLeftLegKg];

    public bool IsValid => Enum.IsDefined(ExamType)
        && (Amounts.Any(value => value is not null) || VisceralFatLevel is not null || BasalMetabolicRateKcal is not null || Score is not null)
        && Amounts.All(BodyMeasurementValues.IsValidAmount)
        && BodyFatPercent is null or <= 100
        && VisceralFatLevel is null or (>= 1 and <= 99)
        && BasalMetabolicRateKcal is null or (>= 1 and <= 9999)
        && Score is null or (>= 1 and <= 200);
}
