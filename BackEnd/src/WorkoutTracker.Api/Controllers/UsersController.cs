using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Features.Authentication;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me")]
public sealed class UsersController(IAuthenticationUseCases authentication) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var account = await authentication.GetCurrentAccountAsync(cancellationToken);
        return account is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "A conta autenticada não está disponível.")
            : Ok(new UserProfileResponse(account.Id, account.Name, account.Email, account.EmailConfirmed, account.IsActive, account.CreatedAt, account.UpdatedAt));
    }

    [HttpPut]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateName(UpdateNameRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.UpdateCurrentNameAsync(request.Name, cancellationToken);
        if (!result.Succeeded)
        {
            return new BadRequestObjectResult(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["name"] = ["Não foi possível atualizar o nome informado."] }));
        }

        return await Get(cancellationToken);
    }

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.ChangeCurrentPasswordAsync(request.CurrentPassword, request.NewPassword, cancellationToken);
        return result.Succeeded
            ? NoContent()
            : new BadRequestObjectResult(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["password"] = ["A senha atual não confere ou a nova senha não atende à política configurada."] }));
    }
}

public sealed record UserProfileResponse(
    Guid Id,
    string Name,
    string Email,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);