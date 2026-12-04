using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Features.WorkoutGroups;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/workout-groups")]
public sealed class WorkoutGroupsController(IWorkoutGroupUseCases groups) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkoutGroupResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await groups.ListAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(WorkoutGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var group = await groups.GetAsync(id, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    [HttpPost]
    [ProducesResponseType(typeof(WorkoutGroupResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(WorkoutGroupRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.CreateAsync(request.Name, request.Description, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = group.Id }, group);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(WorkoutGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, WorkoutGroupRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.UpdateAsync(id, request.Name, request.Description, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(WorkoutGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(int id, WorkoutGroupActiveRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.SetActiveAsync(id, request.IsActive!.Value, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    [HttpPut("{id:int}/current")]
    [ProducesResponseType(typeof(WorkoutGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Select(int id, CancellationToken cancellationToken)
    {
        var result = await groups.SelectAsync(id, cancellationToken);
        return result.Status switch
        {
            SelectionStatus.NotFound => Missing(),
            SelectionStatus.Inactive => Problem(statusCode: StatusCodes.Status409Conflict, title: "Um grupo inativo não pode ser selecionado."),
            _ => Ok(result.Group)
        };
    }

    private ObjectResult Missing() => Problem(statusCode: StatusCodes.Status404NotFound, title: "Grupo de treino não encontrado.");
}
