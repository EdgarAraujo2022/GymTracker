using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Features.WorkoutExecution;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/workout-executions")]
public sealed class WorkoutExecutionsController(IWorkoutExecutionUseCases executions) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(StartWorkoutExecutionRequest request, CancellationToken cancellationToken)
    {
        var result = await executions.StartAsync(request.WorkoutId, cancellationToken);
        return result.Status switch
        {
            StartExecutionStatus.NotFound => Missing(),
            StartExecutionStatus.InactiveWorkout => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "O treino ou seu grupo está inativo."),
            StartExecutionStatus.EmptyWorkout => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Um treino sem exercícios não pode ser iniciado."),
            StartExecutionStatus.AlreadyInProgress => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Já existe uma execução ativa deste treino."),
            _ => CreatedAtAction(nameof(Get), new { id = result.Execution!.Id }, result.Execution)
        };
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var execution = await executions.GetAsync(id, cancellationToken);
        return execution is null ? Missing() : Ok(execution);
    }

    [HttpPut("{executionId:int}/exercises/{executionExerciseId:int}/sets/{number:int}")]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordSet(
        int executionId,
        int executionExerciseId,
        int number,
        RecordWorkoutSetRequest request,
        CancellationToken cancellationToken)
    {
        if (number <= 0)
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["number"] = ["O número da série deve ser maior que zero."]
            }));

        var result = await executions.RecordSetAsync(
            executionId,
            executionExerciseId,
            number,
            request.Load,
            request.Repetitions,
            request.Observation,
            cancellationToken);
        return result.Status switch
        {
            ExecutionMutationStatus.NotFound => Missing(),
            ExecutionMutationStatus.Completed => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "A execução já foi finalizada."),
            _ => Ok(result.Execution)
        };
    }

    [HttpDelete("{executionId:int}/exercises/{executionExerciseId:int}/sets/{number:int}")]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveSet(
        int executionId, int executionExerciseId, int number, CancellationToken cancellationToken)
    {
        var result = await executions.RemoveSetAsync(executionId, executionExerciseId, number, cancellationToken);
        return result.Status switch
        {
            ExecutionMutationStatus.NotFound => Missing(),
            ExecutionMutationStatus.Completed => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "A execução já foi finalizada."),
            _ => Ok(result.Execution)
        };
    }

    [HttpPost("{id:int}/finish")]
    [ProducesResponseType(typeof(WorkoutExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Finish(int id, CancellationToken cancellationToken)
    {
        var result = await executions.FinishAsync(id, cancellationToken);
        return result.Status switch
        {
            ExecutionMutationStatus.NotFound => Missing(),
            ExecutionMutationStatus.Completed => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "A execução já foi finalizada."),
            _ => Ok(result.Execution)
        };
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await executions.DeleteAsync(id, cancellationToken) switch
        {
            ExecutionDeletionStatus.NotFound => Missing(),
            ExecutionDeletionStatus.InProgress => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Só é possível excluir treinos finalizados."),
            _ => NoContent()
        };

    private ObjectResult Missing() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Execução ou recurso não encontrado.");
}
