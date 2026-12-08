using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.Logout;

/// <summary>
/// Revokes the caller's refresh token.
/// </summary>
public sealed class LogoutCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure(Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        return await identityService.RevokeRefreshTokenAsync(
            currentUser.UserId.Value,
            request.RefreshToken.Trim(),
            cancellationToken);
    }
}
