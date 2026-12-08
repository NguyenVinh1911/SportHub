using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Auth.Commands.Register;

/// <summary>
/// Registers a new customer account.
/// </summary>
public sealed record RegisterCommand(
    string FullName,
    string Email,
    string PhoneNumber,
    string Password) : ICommand<Result<AuthResponse>>;
