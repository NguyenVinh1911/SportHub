using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.RefreshToken;

/// <summary>
/// Executes refresh token rotation via <see cref="IIdentityService"/>.
/// </summary>
public sealed class RefreshTokenCommandHandler(
    IIdentityService identityService)
    : IRequestHandler<RefreshTokenCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        return await identityService.RefreshTokenAsync(request.RefreshToken.Trim(), cancellationToken);
    }
}
