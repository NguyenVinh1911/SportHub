using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.Logout;

/// <summary>
/// Revokes the active refresh token of the authenticated user.
/// </summary>
[Authorize]
public sealed record LogoutCommand(string RefreshToken) : ICommand<Result>;
