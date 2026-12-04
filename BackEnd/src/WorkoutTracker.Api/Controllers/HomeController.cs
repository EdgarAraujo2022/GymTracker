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
    public async Task<IActionResult> ResetCycle(int workoutGroupId, CancellationToken cancellationToken)
    {
        var result = await home.ResetCycleAsync(workoutGroupId, cancellationToken);
        return result switch
        {
            CycleResetStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Grupo de treino não encontrado."),
            CycleResetStatus.Inactive => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "O grupo de treino está inativo."),
            CycleResetStatus.Incomplete => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Conclua todos os treinos ativos antes de reiniciar o ciclo."),
            _ => NoContent()
        };
    }
}
