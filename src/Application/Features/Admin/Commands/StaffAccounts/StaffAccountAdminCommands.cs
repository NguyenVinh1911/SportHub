using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Admin.Commands.StaffAccounts;

[Authorize(Roles = "Admin")]
public sealed record GetStaffAccountsQuery : IQuery<Result<IReadOnlyList<StaffAccountDto>>>;

[Authorize(Roles = "Admin")]
public sealed record CreateStaffAccountCommand(
    string FullName,
    string Email,
    string PhoneNumber,
    string Password) : ICommand<Result<StaffAccountDto>>;

[Authorize(Roles = "Admin")]
public sealed record SetStaffLockoutCommand(Guid UserId, bool IsLockedOut) : ICommand<Result>;

public sealed class CreateStaffAccountCommandValidator : AbstractValidator<CreateStaffAccountCommand>
{
    public CreateStaffAccountCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.PhoneNumber).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}

public sealed class StaffAccountAdminHandler(IIdentityService identityService)
    : IRequestHandler<GetStaffAccountsQuery, Result<IReadOnlyList<StaffAccountDto>>>,
      IRequestHandler<CreateStaffAccountCommand, Result<StaffAccountDto>>,
      IRequestHandler<SetStaffLockoutCommand, Result>
{
    public async Task<Result<IReadOnlyList<StaffAccountDto>>> Handle(
        GetStaffAccountsQuery request,
        CancellationToken cancellationToken)
    {
        return Result.Success(await identityService.GetStaffAccountsAsync(cancellationToken));
    }

    public async Task<Result<StaffAccountDto>> Handle(
        CreateStaffAccountCommand request,
        CancellationToken cancellationToken)
    {
        return await identityService.CreateStaffAccountAsync(
            request.FullName,
            request.Email,
            request.PhoneNumber,
            request.Password,
            cancellationToken);
    }

    public async Task<Result> Handle(SetStaffLockoutCommand request, CancellationToken cancellationToken)
    {
        return await identityService.SetUserLockoutAsync(request.UserId, request.IsLockedOut, cancellationToken);
    }
}
