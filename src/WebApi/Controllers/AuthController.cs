using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Commands.Login;
using SportHub.Application.Features.Auth.Commands.Logout;
using SportHub.Application.Features.Auth.Commands.RefreshToken;
using SportHub.Application.Features.Auth.Commands.Register;
using SportHub.Application.Features.Auth.Queries.GetCurrentUser;
using SportHub.Domain.Common;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

/// <summary>
/// Thin HTTP endpoints for authentication and current user profile.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterCommand command,
        CancellationToken cancellationToken)
    {
        Result<AuthResponse> result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        Result<AuthResponse> result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenCommand command,
        CancellationToken cancellationToken)
    {
        Result<AuthResponse> result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutCommand command,
        CancellationToken cancellationToken)
    {
        Result result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        Result<CurrentUserDto> result = await sender.Send(new GetCurrentUserQuery(), cancellationToken);
        return result.ToActionResult(this);
    }
}
