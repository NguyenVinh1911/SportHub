using FluentValidation;

namespace SportHub.Application.Features.Auth.Commands.Register;

/// <summary>
/// Validates registration input constraints before hitting Identity.
/// </summary>
public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithErrorCode("auth.full_name.required").WithMessage("Vui lòng nhập họ và tên.")
            .MaximumLength(120).WithErrorCode("auth.full_name.max_length").WithMessage("Họ và tên tối đa 120 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("auth.email.required").WithMessage("Vui lòng nhập email.")
            .EmailAddress().WithErrorCode("auth.email.invalid").WithMessage("Email không đúng định dạng.")
            .MaximumLength(256);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithErrorCode("auth.phone.required").WithMessage("Vui lòng nhập số điện thoại.")
            .Matches(@"^(?:\+84|0)[0-9]{8,10}$")
            .WithErrorCode("auth.phone.invalid")
            .WithMessage("Số điện thoại phải bắt đầu bằng 0 hoặc +84 và có 9–11 chữ số.");

        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode("auth.password.required").WithMessage("Vui lòng nhập mật khẩu.")
            .MinimumLength(8).WithErrorCode("auth.password.min_length").WithMessage("Mật khẩu phải có ít nhất 8 ký tự.")
            .Matches("[A-Z]").WithErrorCode("auth.password.uppercase").WithMessage("Mật khẩu phải có ít nhất 1 chữ hoa.")
            .Matches("[a-z]").WithErrorCode("auth.password.lowercase").WithMessage("Mật khẩu phải có ít nhất 1 chữ thường.")
            .Matches("[0-9]").WithErrorCode("auth.password.digit").WithMessage("Mật khẩu phải có ít nhất 1 chữ số.");
    }
}
