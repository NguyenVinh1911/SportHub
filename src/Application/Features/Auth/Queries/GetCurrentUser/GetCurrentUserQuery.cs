using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
/// Retrieves the profile of the currently authenticated caller.
/// </summary>
[Authorize]
public sealed record GetCurrentUserQuery : IQuery<Result<CurrentUserDto>>;
