using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Application.Features.WorkoutExecution;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/exercises")]
public sealed class ExercisesController(IExerciseUseCases exercises, IWorkoutExecutionUseCases executions, IExerciseImageService images) : ControllerBase
{
    [HttpPut("{id:int}/image")]
    [RequestSizeLimit(10 * 1024 * 1024 + 65536)]
    [ProducesResponseType(typeof(ExerciseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, CancellationToken cancellationToken)
    {
        var (exercise, invalid) = await images.SaveAsync(id, file, cancellationToken);
        if (invalid) return Problem(statusCode: 400, title: "Selecione uma imagem JPEG ou PNG válida de até 10 MB e 100 megapixels.");
        return exercise is null ? Missing() : Ok(exercise);
    }

    [HttpDelete("{id:int}/image")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveImage(int id, CancellationToken cancellationToken) =>
        await images.RemoveAsync(id, cancellationToken) is null ? Missing() : NoContent();

    [HttpGet("{id:int}/images/{version:guid}/{extension}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImage(int id, Guid version, string extension, CancellationToken cancellationToken)
    {
        var image = await images.OpenAsync(id, version, extension, cancellationToken);
        if (image is null) return Missing();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Value.Stream, image.Value.ContentType);
    }

    [HttpGet("{id:int}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<ExerciseHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> History(int id, CancellationToken cancellationToken)
    {
        var history = await executions.GetExerciseHistoryAsync(id, cancellationToken);
        return history is null ? Missing() : Ok(history);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ExerciseResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] bool includeInactive, CancellationToken cancellationToken) =>
        Ok(await exercises.ListAsync(includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ExerciseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var exercise = await exercises.GetAsync(id, cancellationToken);
        return exercise is null ? Missing() : Ok(exercise);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ExerciseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(ExerciseRequest request, CancellationToken cancellationToken)
    {
        var result = await exercises.CreateAsync(request.MuscleGroupId, request.Name, request.Description, cancellationToken);
        return result.Status switch
        {
            ExerciseWriteStatus.NotFound => Missing(),
            ExerciseWriteStatus.InactiveMuscleGroup => InactiveGroup(),
            _ => CreatedAtAction(nameof(Get), new { id = result.Exercise!.Id }, result.Exercise)
        };
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ExerciseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, ExerciseRequest request, CancellationToken cancellationToken)
    {
        var result = await exercises.UpdateAsync(id, request.MuscleGroupId, request.Name, request.Description, cancellationToken);
        return result.Status switch
        {
            ExerciseWriteStatus.NotFound => Missing(),
            ExerciseWriteStatus.InactiveMuscleGroup => InactiveGroup(),
            _ => Ok(result.Exercise)
        };
    }

    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(ExerciseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(int id, ExerciseActiveRequest request, CancellationToken cancellationToken)
    {
        var exercise = await exercises.SetActiveAsync(id, request.IsActive!.Value, cancellationToken);
        return exercise is null ? Missing() : Ok(exercise);
    }

    private ObjectResult Missing() => Problem(statusCode: StatusCodes.Status404NotFound, title: "Exercício ou grupo muscular não encontrado.");
    private ObjectResult InactiveGroup() => Problem(statusCode: StatusCodes.Status409Conflict, title: "O grupo muscular está inativo.");
}
