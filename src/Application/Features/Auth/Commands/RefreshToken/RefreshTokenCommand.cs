using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.RefreshToken;

/// <summary>
/// Rotates a valid refresh token for a new JWT access token pair.
/// </summary>
public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<Result<AuthResponse>>;
