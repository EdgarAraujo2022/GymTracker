using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Api.Contracts;

/// <summary>Dados para criar ou atualizar um grupo de treino.</summary>
public sealed record WorkoutGroupRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; init; }
}

/// <summary>Novo estado de ativação de um grupo de treino.</summary>
public sealed record WorkoutGroupActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}
