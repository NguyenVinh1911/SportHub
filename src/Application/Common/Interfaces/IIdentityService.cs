using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Queries.GetCurrentUser;
using SportHub.Domain.Common;

namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Identity and JWT/RefreshToken operations delegated to Infrastructure.
/// </summary>
public interface IIdentityService
{
    Task<Result<AuthResponse>> RegisterCustomerAsync(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        CancellationToken cancellationToken);

    Task<Result<AuthResponse>> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<Result<AuthResponse>> RefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken);

    Task<Result> RevokeRefreshTokenAsync(
        Guid userId,
        string refreshToken,
        CancellationToken cancellationToken);

    Task<Result<CurrentUserDto>> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StaffAccountDto>> GetStaffAccountsAsync(CancellationToken cancellationToken);

    Task<Result<StaffAccountDto>> CreateStaffAccountAsync(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        CancellationToken cancellationToken);

    Task<Result> SetUserLockoutAsync(
        Guid userId,
        bool isLockedOut,
        CancellationToken cancellationToken);
}
