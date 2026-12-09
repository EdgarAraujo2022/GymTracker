using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Application.Features.WorkoutExecution;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/workouts")]
public sealed class WorkoutsController(IWorkoutUseCases workouts, IWorkoutExecutionUseCases executions) : ControllerBase
{
    [HttpGet("{id:int}/active-execution")]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActiveExecution(int id, CancellationToken cancellationToken)
    {
        var result = await executions.GetActiveAsync(id, cancellationToken);
        if (!result.WorkoutFound) return Missing();
        return result.Execution is null ? NoContent() : Ok(result.Execution);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkoutResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int? workoutGroupId, [FromQuery] bool includeInactive, CancellationToken cancellationToken) =>
        Ok(await workouts.ListAsync(workoutGroupId, includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var workout = await workouts.GetAsync(id, cancellationToken);
        return workout is null ? Missing() : Ok(workout);
    }

    [HttpPost]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateWorkoutRequest request, CancellationToken cancellationToken)
    {
        var result = await workouts.CreateAsync(
            request.WorkoutGroupId,
            request.Name,
            request.Description,
            request.Order,
            request.Exercises.Select(item => new WorkoutExerciseInput(
                item.ExerciseId,
                item.Order,
                item.Sets,
                item.Repetitions,
                item.RestSeconds!.Value,
                item.Observation,
                item.SuggestedWeight)).ToArray(),
            cancellationToken);

        return result.Status switch
        {
            WorkoutCreateStatus.NotFound or WorkoutCreateStatus.InvalidExercise => Missing(),
            WorkoutCreateStatus.InactiveWorkoutGroup => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "O grupo de treino está inativo."),
            WorkoutCreateStatus.InactiveExercise => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Um ou mais exercícios estão inativos."),
            WorkoutCreateStatus.InvalidConfiguration => ValidationFailure(
                "Os exercícios não podem ser repetidos e suas ordens devem ser únicas."),
            _ => CreatedAtAction(nameof(Get), new { id = result.Workout!.Id }, result.Workout)
        };
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, UpdateWorkoutRequest request, CancellationToken cancellationToken) =>
        WriteResult(await workouts.UpdateAsync(
            id, request.Name, request.Description, request.Order, cancellationToken));

    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(int id, WorkoutActiveRequest request, CancellationToken cancellationToken) =>
        WriteResult(await workouts.SetActiveAsync(id, request.IsActive!.Value, cancellationToken));

    [HttpPost("{id:int}/exercises")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddExercise(
        int id, CreateWorkoutExerciseRequest request, CancellationToken cancellationToken)
    {
        var result = await workouts.AddExerciseAsync(id, new WorkoutExerciseInput(
            request.ExerciseId, request.Order, request.Sets, request.Repetitions,
            request.RestSeconds!.Value, request.Observation, request.SuggestedWeight), cancellationToken);
        return result.Status == WorkoutWriteStatus.Updated
            ? CreatedAtAction(nameof(Get), new { id }, result.Workout)
            : WriteResult(result);
    }

    [HttpPut("{id:int}/exercises/{workoutExerciseId:int}")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateExercise(
        int id, int workoutExerciseId, UpdateWorkoutExerciseRequest request, CancellationToken cancellationToken) =>
        WriteResult(await workouts.UpdateExerciseAsync(
            id, workoutExerciseId, request.Order, request.Sets, request.Repetitions,
            request.RestSeconds!.Value, request.Observation, request.SuggestedWeight, cancellationToken));

    [HttpDelete("{id:int}/exercises/{workoutExerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveExercise(int id, int workoutExerciseId, CancellationToken cancellationToken)
    {
        var result = await workouts.RemoveExerciseAsync(id, workoutExerciseId, cancellationToken);
        return result.Status == WorkoutWriteStatus.Updated ? NoContent() : WriteResult(result);
    }

    private IActionResult WriteResult(WorkoutWriteResult result) => result.Status switch
    {
        WorkoutWriteStatus.NotFound => Missing(),
        WorkoutWriteStatus.InactiveExercise => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "O exercício está inativo."),
        WorkoutWriteStatus.DuplicateExercise => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "O exercício já foi adicionado ao treino."),
        WorkoutWriteStatus.DuplicateOrder => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "A ordem dos exercícios não pode se repetir."),
        _ => Ok(result.Workout)
    };

    private ObjectResult Missing() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Treino, grupo ou exercício não encontrado.");

    private ObjectResult ValidationFailure(string detail) =>
        BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["exercises"] = [detail]
        }));
}
