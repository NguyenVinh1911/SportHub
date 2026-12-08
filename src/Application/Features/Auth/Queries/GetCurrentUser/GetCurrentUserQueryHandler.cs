using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
/// Resolves current user details from <see cref="IIdentityService"/>.
/// </summary>
public sealed class GetCurrentUserQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserDto>>
{
    public async Task<Result<CurrentUserDto>> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<CurrentUserDto>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        return await identityService.GetUserByIdAsync(currentUser.UserId.Value, cancellationToken);
    }
}
