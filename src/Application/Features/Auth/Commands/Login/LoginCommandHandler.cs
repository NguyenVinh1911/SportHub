using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.Login;

/// <summary>
/// Authenticates the user and returns access + refresh tokens.
/// </summary>
public sealed class LoginCommandHandler(
    IIdentityService identityService)
    : IRequestHandler<LoginCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        return await identityService.LoginAsync(
            request.Email.Trim().ToLowerInvariant(),
            request.Password,
            cancellationToken);
    }
}
