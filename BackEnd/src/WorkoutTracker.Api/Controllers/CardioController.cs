using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Application.Features.Cardio;

namespace WorkoutTracker.Api.Controllers;

/// <summary>Dados para iniciar uma atividade de cardio.</summary>
public sealed record StartCardioRequest
{
    [Range(1, int.MaxValue)]
    public int ExerciseId { get; init; }
}

/// <summary>Dados opcionais de uma atividade concluída.</summary>
public sealed record FinishCardioRequest
{
    [Range(typeof(decimal), "0", "9999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? DistanceKm { get; init; }
    [StringLength(500)]
    public string? Observation { get; init; }
}

/// <summary>Atividade de cardio informada manualmente.</summary>
public sealed record ManualCardioRequest
{
    [Range(1, int.MaxValue)]
    public int ExerciseId { get; init; }
    [Range(1, int.MaxValue)]
    public int DurationSeconds { get; init; }
    [Range(typeof(decimal), "0", "9999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? DistanceKm { get; init; }
    [StringLength(500)]
    public string? Observation { get; init; }
}

[ApiController]
[Authorize]
[Route("api/cardio")]
public sealed class CardioController(ICardioUseCases cardio) : ControllerBase
{
    [HttpGet("exercises")]
    [ProducesResponseType(typeof(IReadOnlyList<CardioExerciseResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Exercises(CancellationToken cancellationToken) =>
        Ok(await cardio.ExercisesAsync(cancellationToken));

    [HttpGet("active")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Active(CancellationToken cancellationToken) =>
        Ok(await cardio.ActiveAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var result = await cardio.GetAsync(id, cancellationToken);
        return result is null ? Missing() : Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(StartCardioRequest request, CancellationToken cancellationToken) =>
        Created(await cardio.StartAsync(request.ExerciseId, cancellationToken));

    [HttpPost("manual")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Manual(ManualCardioRequest request, CancellationToken cancellationToken)
    {
        if (!ValidDistance(request.DistanceKm)) return InvalidDistance();
        return Created(await cardio.ManualAsync(request.ExerciseId, request.DurationSeconds, request.DistanceKm, request.Observation, cancellationToken));
    }

    [HttpPost("{id:int}/pause")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pause(int id, CancellationToken cancellationToken) =>
        Mutation(await cardio.PauseAsync(id, cancellationToken));

    [HttpPost("{id:int}/resume")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resume(int id, CancellationToken cancellationToken) =>
        Mutation(await cardio.ResumeAsync(id, cancellationToken));

    [HttpPost("{id:int}/finish")]
    [ProducesResponseType(typeof(CardioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Finish(int id, FinishCardioRequest request, CancellationToken cancellationToken)
    {
        if (!ValidDistance(request.DistanceKm)) return InvalidDistance();
        return Mutation(await cardio.FinishAsync(id, request.DistanceKm, request.Observation, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Discard(int id, CancellationToken cancellationToken) =>
        Removal(await cardio.DiscardAsync(id, cancellationToken));

    [HttpDelete("history/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCompleted(int id, CancellationToken cancellationToken) =>
        Removal(await cardio.DeleteCompletedAsync(id, cancellationToken));

    private IActionResult Removal(CardioStatus status) => status switch
    {
        CardioStatus.Success => NoContent(),
        CardioStatus.NotFound => Missing(),
        _ => ConflictState()
    };

    private IActionResult Created(CardioResult result) => result.Status switch
    {
        CardioStatus.Success => CreatedAtAction(nameof(Get), new { id = result.Execution!.Id }, result.Execution),
        CardioStatus.NotFound => Missing(),
        _ => ConflictState()
    };

    private IActionResult Mutation(CardioResult result) => result.Status switch
    {
        CardioStatus.Success => Ok(result.Execution),
        CardioStatus.NotFound => Missing(),
        _ => ConflictState()
    };

    private ObjectResult Missing() => Problem(statusCode: 404, title: "Atividade ou exercício de cardio não encontrado.");
    private ObjectResult ConflictState() => Problem(statusCode: 409, title: "Não é possível realizar esta operação no estado atual do cardio.");
    private static bool ValidDistance(decimal? distance) => distance is null || decimal.Round(distance.Value, 3) == distance;
    private ObjectResult InvalidDistance() => Problem(statusCode: 400, title: "A distância deve ter no máximo três casas decimais.");
}
