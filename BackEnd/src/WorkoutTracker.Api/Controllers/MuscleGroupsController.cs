using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Features.MuscleGroups;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/muscle-groups")]
public sealed class MuscleGroupsController(IMuscleGroupUseCases groups) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MuscleGroupResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] bool includeInactive, CancellationToken cancellationToken) =>
        Ok(await groups.ListAsync(includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MuscleGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var group = await groups.GetAsync(id, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    [HttpPost]
    [ProducesResponseType(typeof(MuscleGroupResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(MuscleGroupRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.CreateAsync(request.Name, request.Description, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = group.Id }, group);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(MuscleGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, MuscleGroupRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.UpdateAsync(id, request.Name, request.Description, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(MuscleGroupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(int id, MuscleGroupActiveRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.SetActiveAsync(id, request.IsActive!.Value, cancellationToken);
        return group is null ? Missing() : Ok(group);
    }

    private ObjectResult Missing() => Problem(statusCode: StatusCodes.Status404NotFound, title: "Grupo muscular não encontrado.");
}
