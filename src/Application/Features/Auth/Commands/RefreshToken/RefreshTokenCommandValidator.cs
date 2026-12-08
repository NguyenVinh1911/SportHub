using FluentValidation;

namespace SportHub.Application.Features.Auth.Commands.RefreshToken;

/// <summary>
/// Validates refresh token presence.
/// </summary>
public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithErrorCode("auth.refresh_token.required").WithMessage("Refresh token không hợp lệ.");
    }
}
