using System.Text.Json.Serialization;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.BodyMeasurements;

/// <summary>Registro de peso (kg) e medidas corporais (cm) em uma data.</summary>
public sealed record BodyMeasurementResponse(
    int Id, DateOnly MeasuredOn, decimal? WeightKg, decimal? NeckCm, decimal? ChestCm, decimal? AbdomenCm,
    decimal? HipsCm, decimal? ThighCm, decimal? BicepsCm, decimal? CalfCm, BodyCompositionData? Composition = null);

/// <summary>Dados do exame de bioimpedância: massas em kg, água em litros, metabolismo basal em kcal.</summary>
public sealed record BodyCompositionData(
    [property: JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<BodyExamType>))] BodyExamType ExamType,
    decimal? SkeletalMuscleKg, decimal? BodyFatKg, decimal? BodyFatPercent, int? VisceralFatLevel, decimal? BodyWaterL,
    int? BasalMetabolicRateKcal, int? Score, decimal? LeanRightArmKg, decimal? LeanLeftArmKg, decimal? LeanTrunkKg,
    decimal? LeanRightLegKg, decimal? LeanLeftLegKg)
{
    public BodyComposition ToDomain() => new()
    {
        ExamType = ExamType,
        SkeletalMuscleKg = SkeletalMuscleKg,
        BodyFatKg = BodyFatKg,
        BodyFatPercent = BodyFatPercent,
        VisceralFatLevel = VisceralFatLevel,
        BodyWaterL = BodyWaterL,
        BasalMetabolicRateKcal = BasalMetabolicRateKcal,
        Score = Score,
        LeanRightArmKg = LeanRightArmKg,
        LeanLeftArmKg = LeanLeftArmKg,
        LeanTrunkKg = LeanTrunkKg,
        LeanRightLegKg = LeanRightLegKg,
        LeanLeftLegKg = LeanLeftLegKg
    };

    public static BodyCompositionData? From(BodyComposition? item) => item is null ? null : new(
        item.ExamType, item.SkeletalMuscleKg, item.BodyFatKg, item.BodyFatPercent, item.VisceralFatLevel, item.BodyWaterL,
        item.BasalMetabolicRateKcal, item.Score, item.LeanRightArmKg, item.LeanLeftArmKg, item.LeanTrunkKg,
        item.LeanRightLegKg, item.LeanLeftLegKg);
}

public enum BodyMeasurementStatus { Success, NotFound, InvalidValues, InvalidDate, DuplicateDate }
public sealed record BodyMeasurementResult(BodyMeasurementStatus Status, BodyMeasurementResponse? Measurement);

public interface IBodyMeasurementRepository
{
    /// <summary>Lista os registros do usuário, do mais recente ao mais antigo.</summary>
    Task<IReadOnlyList<BodyMeasurement>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<BodyMeasurement?> FindAsync(Guid userId, int id, CancellationToken cancellationToken);
    /// <summary>Peso mais recente até a data; se não houver, o primeiro registrado depois dela.</summary>
    Task<decimal?> FindWeightAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);
    void Add(BodyMeasurement measurement);
    /// <summary>Retorna <c>false</c> quando o usuário já possui outro registro na mesma data.</summary>
    Task<bool> TrySaveAsync(CancellationToken cancellationToken);
}

public interface IBodyMeasurementUseCases
{
    Task<IReadOnlyList<BodyMeasurementResponse>> ListAsync(CancellationToken cancellationToken);
    Task<BodyMeasurementResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<BodyMeasurementResult> CreateAsync(DateOnly measuredOn, BodyMeasurementValues values, CancellationToken cancellationToken);
    Task<BodyMeasurementResult> UpdateAsync(int id, DateOnly measuredOn, BodyMeasurementValues values, CancellationToken cancellationToken);
}

public sealed class BodyMeasurementService(IBodyMeasurementRepository repository, ICurrentUser currentUser, IClock clock) : IBodyMeasurementUseCases
{
    private static readonly DateOnly EarliestDate = new(1900, 1, 1);

    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<IReadOnlyList<BodyMeasurementResponse>> ListAsync(CancellationToken cancellationToken) =>
        (await repository.ListAsync(UserId, cancellationToken)).Select(Map).ToList();

    public async Task<BodyMeasurementResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var measurement = await repository.FindAsync(UserId, id, cancellationToken);
        return measurement is null ? null : Map(measurement);
    }

    public async Task<BodyMeasurementResult> CreateAsync(DateOnly measuredOn, BodyMeasurementValues values, CancellationToken cancellationToken)
    {
        var userId = UserId;
        if (Validate(measuredOn, values) is { } invalid) return new(invalid, null);
        var measurement = BodyMeasurement.Create(userId, measuredOn, values);
        repository.Add(measurement);
        return await SaveAsync(measurement, cancellationToken);
    }

    public async Task<BodyMeasurementResult> UpdateAsync(int id, DateOnly measuredOn, BodyMeasurementValues values, CancellationToken cancellationToken)
    {
        var measurement = await repository.FindAsync(UserId, id, cancellationToken);
        if (measurement is null) return new(BodyMeasurementStatus.NotFound, null);
        if (Validate(measuredOn, values) is { } invalid) return new(invalid, null);
        measurement.Update(measuredOn, values);
        return await SaveAsync(measurement, cancellationToken);
    }

    private async Task<BodyMeasurementResult> SaveAsync(BodyMeasurement measurement, CancellationToken cancellationToken) =>
        await repository.TrySaveAsync(cancellationToken)
            ? new(BodyMeasurementStatus.Success, Map(measurement))
            : new(BodyMeasurementStatus.DuplicateDate, null);

    private BodyMeasurementStatus? Validate(DateOnly measuredOn, BodyMeasurementValues values)
    {
        // Sem fuso por usuário: aceita a data que já começou no fuso mais adiantado (UTC+14).
        var latestDate = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime.AddHours(14));
        if (measuredOn < EarliestDate || measuredOn > latestDate) return BodyMeasurementStatus.InvalidDate;
        return values.AreValid ? null : BodyMeasurementStatus.InvalidValues;
    }

    private static BodyMeasurementResponse Map(BodyMeasurement item) => new(
        item.Id, item.MeasuredOn, item.WeightKg, item.NeckCm, item.ChestCm, item.AbdomenCm,
        item.HipsCm, item.ThighCm, item.BicepsCm, item.CalfCm, BodyCompositionData.From(item.Composition));
}
