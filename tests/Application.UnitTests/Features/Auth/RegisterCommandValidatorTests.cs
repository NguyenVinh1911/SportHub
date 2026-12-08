using FluentAssertions;
using FluentValidation.TestHelper;
using SportHub.Application.Features.Auth.Commands.Register;

namespace SportHub.Application.UnitTests.Features.Auth;

public sealed class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var command = new RegisterCommand("Nguyễn Văn A", "user@sporthub.vn", "0909123456", "Secret123");

        TestValidationResult<RegisterCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("", "user@sporthub.vn", "0909123456", "Secret123", nameof(RegisterCommand.FullName))]
    [InlineData("Nguyễn Văn A", "not-an-email", "0909123456", "Secret123", nameof(RegisterCommand.Email))]
    [InlineData("Nguyễn Văn A", "user@sporthub.vn", "123", "Secret123", nameof(RegisterCommand.PhoneNumber))]
    [InlineData("Nguyễn Văn A", "user@sporthub.vn", "0909123456", "weak", nameof(RegisterCommand.Password))]
    public void Validate_InvalidField_HasValidationError(
        string fullName,
        string email,
        string phone,
        string password,
        string expectedProperty)
    {
        var command = new RegisterCommand(fullName, email, phone, password);

        TestValidationResult<RegisterCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(expectedProperty);
    }
}
