using FluentValidation;

namespace SportHub.Application.Features.Auth.Commands.Login;

/// <summary>
/// Validates login credentials format.
/// </summary>
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("auth.email.required").WithMessage("Vui lòng nhập email.")
            .EmailAddress().WithErrorCode("auth.email.invalid").WithMessage("Email không đúng định dạng.");

        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode("auth.password.required").WithMessage("Vui lòng nhập mật khẩu.");
    }
}
