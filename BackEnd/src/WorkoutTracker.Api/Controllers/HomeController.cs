using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Application.Features.Home;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/home")]
public sealed class HomeController(IHomeUseCases home) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(HomeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get(
        [FromQuery] int month,
        [FromQuery] int year,
        CancellationToken cancellationToken)
    {
        if (month is < 1 or > 12 || year is < 1 or > 9999 || (month == 12 && year == 9999))
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["month/year"] = ["Informe um mês entre 1 e 12 e um ano válido."]
            }));

        return Ok(await home.GetAsync(month, year, cancellationToken));
    }

    [HttpPost("workout-groups/{workoutGroupId:int}/cycle/reset")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ResetCycle(int workoutGroupId, CancellationToken cancellationToken) =>
        CycleResult(await home.ResetCycleAsync(workoutGroupId, cancellationToken));

    [HttpPost("workout-groups/{workoutGroupId:int}/cycle/next")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AdvanceCycle(int workoutGroupId, CancellationToken cancellationToken) =>
        CycleResult(await home.AdvanceCycleAsync(workoutGroupId, cancellationToken));

    private IActionResult CycleResult(CycleResetStatus status) => status switch
    {
        CycleResetStatus.NotFound => Problem(
            statusCode: StatusCodes.Status404NotFound, title: "Grupo de treino não encontrado."),
        CycleResetStatus.Inactive => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "O grupo de treino está inativo."),
        CycleResetStatus.InProgress => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "Finalize o treino em andamento antes de alterar o ciclo."),
        CycleResetStatus.NothingCompleted => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "O ciclo já está no início."),
        CycleResetStatus.Incomplete => Problem(
            statusCode: StatusCodes.Status409Conflict, title: "Conclua todos os treinos ativos antes de iniciar o próximo ciclo."),
        _ => NoContent()
    };
}
