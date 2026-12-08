using FluentAssertions;
using NSubstitute;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Commands.Register;
using SportHub.Domain.Common;

namespace SportHub.Application.UnitTests.Features.Auth;

public sealed class RegisterCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidRequest_NormalizesEmailAndDelegatesToIdentityService()
    {
        IIdentityService identityService = Substitute.For<IIdentityService>();
        var expectedResponse = new AuthResponse(
            "jwt-token",
            DateTimeOffset.UtcNow.AddMinutes(30),
            "refresh-token",
            new AuthUserInfo(Guid.NewGuid(), "Nguyễn Văn A", "user@sporthub.vn", "0909123456", ["Customer"]));

        identityService.RegisterCustomerAsync(
                "Nguyễn Văn A",
                "user@sporthub.vn",
                "0909123456",
                "Secret123",
                Arg.Any<CancellationToken>())
            .Returns(Result.Success(expectedResponse));

        var handler = new RegisterCommandHandler(identityService);
        var command = new RegisterCommand("  Nguyễn Văn A ", " USER@SPORTHUB.VN ", "0909 123 456", "Secret123");

        Result<AuthResponse> result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(expectedResponse);
    }
}
