using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;
using SportHub.Domain.ValueObjects;

namespace SportHub.Application.Features.Auth.Commands.Register;

/// <summary>
/// Handles customer registration via <see cref="IIdentityService"/>.
/// </summary>
public sealed class RegisterCommandHandler(
    IIdentityService identityService)
    : IRequestHandler<RegisterCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        Result<PhoneNumber> phoneResult = PhoneNumber.Create(request.PhoneNumber);
        if (phoneResult.IsFailure)
        {
            return Result.Failure<AuthResponse>(phoneResult.Error);
        }

        return await identityService.RegisterCustomerAsync(
            request.FullName.Trim(),
            request.Email.Trim().ToLowerInvariant(),
            phoneResult.Value.Value,
            request.Password,
            cancellationToken);
    }
}
