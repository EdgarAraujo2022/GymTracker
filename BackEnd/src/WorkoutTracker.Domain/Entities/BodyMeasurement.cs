namespace WorkoutTracker.Domain.Entities;

/// <summary>
/// Peso em quilogramas e medidas corporais em centímetros; nulo significa não informado.
/// Um exame de bioimpedância exige o peso da mesma data.
/// </summary>
public sealed record BodyMeasurementValues(
    decimal? WeightKg, decimal? NeckCm, decimal? ChestCm, decimal? AbdomenCm,
    decimal? HipsCm, decimal? ThighCm, decimal? BicepsCm, decimal? CalfCm,
    BodyComposition? Composition = null)
{
    public const decimal Minimum = 0.01m;
    public const decimal Maximum = 999.99m;

    private decimal?[] All => [WeightKg, NeckCm, ChestCm, AbdomenCm, HipsCm, ThighCm, BicepsCm, CalfCm];

    public bool HasAnyValue => All.Any(value => value is not null);

    public bool AreValid => HasAnyValue && All.All(IsValidAmount)
        && (Composition is null || (WeightKg is not null && Composition.IsValid));

    internal static bool IsValidAmount(decimal? value) =>
        value is null || (value >= Minimum && value <= Maximum && decimal.Round(value.Value, 2) == value);
}

public sealed class BodyMeasurement
{
    private BodyMeasurement() { }

    public int Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly MeasuredOn { get; private set; }
    public decimal? WeightKg { get; private set; }
    public decimal? NeckCm { get; private set; }
    public decimal? ChestCm { get; private set; }
    public decimal? AbdomenCm { get; private set; }
    public decimal? HipsCm { get; private set; }
    public decimal? ThighCm { get; private set; }
    public decimal? BicepsCm { get; private set; }
    public decimal? CalfCm { get; private set; }
    public BodyComposition? Composition { get; private set; }

    public static BodyMeasurement Create(Guid userId, DateOnly measuredOn, BodyMeasurementValues values)
    {
        if (userId == Guid.Empty) throw new ArgumentException("Usuário inválido.", nameof(userId));
        var measurement = new BodyMeasurement { UserId = userId };
        measurement.Update(measuredOn, values);
        return measurement;
    }

    public void Update(DateOnly measuredOn, BodyMeasurementValues values)
    {
        if (!values.AreValid) throw new ArgumentException("Informe ao menos uma medida válida.", nameof(values));
        MeasuredOn = measuredOn;
        WeightKg = values.WeightKg;
        NeckCm = values.NeckCm;
        ChestCm = values.ChestCm;
        AbdomenCm = values.AbdomenCm;
        HipsCm = values.HipsCm;
        ThighCm = values.ThighCm;
        BicepsCm = values.BicepsCm;
        CalfCm = values.CalfCm;
        Composition = values.Composition is null ? null : values.Composition with { };
    }
}
