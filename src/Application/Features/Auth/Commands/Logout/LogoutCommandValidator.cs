using FluentValidation;

namespace SportHub.Application.Features.Auth.Commands.Logout;

/// <summary>
/// Validates logout request payload.
/// </summary>
public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithErrorCode("auth.refresh_token.required").WithMessage("Refresh token không được để trống.");
    }
}
