using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.Login;

/// <summary>
/// Authenticates an existing user using email and password.
/// </summary>
public sealed record LoginCommand(
    string Email,
    string Password) : ICommand<Result<AuthResponse>>;
