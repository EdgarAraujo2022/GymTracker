using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Api.Contracts;

internal sealed class WeightPrecisionAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null || value is decimal weight && decimal.Round(weight, 2) == weight;
}

/// <summary>Dados para criar um treino e seus exercícios planejados.</summary>
public sealed record CreateWorkoutRequest
{
    [Range(1, int.MaxValue)]
    public int WorkoutGroupId { get; init; }

    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; init; }

    [Range(1, int.MaxValue)]
    public int Order { get; init; }

    [Required, MinLength(1)]
    public IReadOnlyList<CreateWorkoutExerciseRequest> Exercises { get; init; } = [];
}

/// <summary>Configuração inicial de um exercício associado ao treino.</summary>
public sealed record CreateWorkoutExerciseRequest
{
    [Range(1, int.MaxValue)]
    public int ExerciseId { get; init; }

    [Range(1, int.MaxValue)]
    public int Order { get; init; }

    [Range(1, int.MaxValue)]
    public int Sets { get; init; }

    [Required, StringLength(20, MinimumLength = 1)]
    public string Repetitions { get; init; } = string.Empty;

    [Required, Range(0, int.MaxValue)]
    public int? RestSeconds { get; init; }

    [StringLength(500)]
    public string? Observation { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [WeightPrecision(ErrorMessage = "O peso sugerido deve ter no máximo duas casas decimais.")]
    public decimal? SuggestedWeight { get; init; }
}

/// <summary>Dados cadastrais editáveis de um treino, mantendo seu grupo original.</summary>
public sealed record UpdateWorkoutRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; init; }

    [Range(1, int.MaxValue)]
    public int Order { get; init; }
}

/// <summary>Novo estado de ativação de um treino.</summary>
public sealed record WorkoutActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

/// <summary>Configuração de um exercício já associado ao treino.</summary>
public sealed record UpdateWorkoutExerciseRequest
{
    [Range(1, int.MaxValue)]
    public int Order { get; init; }

    [Range(1, int.MaxValue)]
    public int Sets { get; init; }

    [Required, StringLength(20, MinimumLength = 1)]
    public string Repetitions { get; init; } = string.Empty;

    [Required, Range(0, int.MaxValue)]
    public int? RestSeconds { get; init; }

    [StringLength(500)]
    public string? Observation { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [WeightPrecision(ErrorMessage = "O peso sugerido deve ter no máximo duas casas decimais.")]
    public decimal? SuggestedWeight { get; init; }
}

/// <summary>Identifica o treino a iniciar.</summary>
public sealed record StartWorkoutExecutionRequest
{
    [Range(1, int.MaxValue)]
    public int WorkoutId { get; init; }
}

/// <summary>Dados reais registrados para uma série.</summary>
public sealed record RecordWorkoutSetRequest
{
    [Range(typeof(decimal), "0", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Load { get; init; }

    [Range(1, int.MaxValue)]
    public int Repetitions { get; init; }

    [StringLength(500)]
    public string? Observation { get; init; }
}
