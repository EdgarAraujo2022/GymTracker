using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Api.Contracts;

/// <summary>Dados para criar ou atualizar um exercício.</summary>
public sealed record ExerciseRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int MuscleGroupId { get; init; }

    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; init; }

    public string? ImageReference { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ImageReference is not null)
            yield return new ValidationResult(
                "O armazenamento de imagens ainda não está disponível.", [nameof(ImageReference)]);
    }
}

/// <summary>Novo estado de ativação de um exercício.</summary>
public sealed record ExerciseActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}
