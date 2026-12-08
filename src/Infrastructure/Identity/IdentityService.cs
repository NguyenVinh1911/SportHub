using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Queries.GetCurrentUser;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.Infrastructure.Persistence;

namespace SportHub.Infrastructure.Identity;

/// <summary>
/// Implements authentication, role assignment, and refresh token rotation using ASP.NET Core Identity.
/// </summary>
public sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider) : IIdentityService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<Result<AuthResponse>> RegisterCustomerAsync(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        CancellationToken cancellationToken)
    {
        bool emailExists = await userManager.Users
            .AsNoTracking()
            .AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), cancellationToken);

        if (emailExists)
        {
            return Result.Failure<AuthResponse>(
                Error.Conflict("auth.email.exists", "Email đã được đăng ký."));
        }

        DateTimeOffset nowUtc = timeProvider.GetUtcNow();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phoneNumber,
            CreatedAtUtc = nowUtc
        };

        IdentityResult createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            string message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return Result.Failure<AuthResponse>(
                Error.Validation("auth.register.failed", message));
        }

        IdentityResult roleResult = await userManager.AddToRoleAsync(user, nameof(UserRole.Customer));
        if (!roleResult.Succeeded)
        {
            return Result.Failure<AuthResponse>(
                Error.Failure("auth.role_assignment.failed", "Không thể gán quyền khách hàng."));
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("auth.invalid_credentials", "Email hoặc mật khẩu không đúng."));
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Result.Failure<AuthResponse>(
                Error.Forbidden("auth.locked_out", "Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần."));
        }

        bool passwordValid = await userManager.CheckPasswordAsync(user, password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("auth.invalid_credentials", "Email hoặc mật khẩu không đúng."));
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        DateTimeOffset nowUtc = timeProvider.GetUtcNow();
        string tokenHash = HashToken(refreshToken);

        RefreshToken? existingToken = await dbContext.RefreshTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null || !existingToken.IsActive(nowUtc))
        {
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("auth.refresh_token.invalid", "Phiên đăng nhập đã hết hạn hoặc không hợp lệ."));
        }

        existingToken.RevokedAtUtc = nowUtc;
        return await IssueTokensAsync(existingToken.User, cancellationToken);
    }

    public async Task<Result> RevokeRefreshTokenAsync(
        Guid userId,
        string refreshToken,
        CancellationToken cancellationToken)
    {
        DateTimeOffset nowUtc = timeProvider.GetUtcNow();
        string tokenHash = HashToken(refreshToken);

        RefreshToken? existingToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(x => x.UserId == userId && x.TokenHash == tokenHash, cancellationToken);

        if (existingToken is not null && existingToken.RevokedAtUtc is null)
        {
            existingToken.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result<CurrentUserDto>> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        ApplicationUser? user = await userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<CurrentUserDto>(
                Error.NotFound("auth.user.not_found", "Không tìm thấy người dùng."));
        }

        IList<string> roles = await userManager.GetRolesAsync(user);

        return Result.Success(new CurrentUserDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.PhoneNumber ?? string.Empty,
            roles.ToArray()));
    }

    public async Task<IReadOnlyList<StaffAccountDto>> GetStaffAccountsAsync(CancellationToken cancellationToken)
    {
        IList<ApplicationUser> staffUsers = await userManager.GetUsersInRoleAsync(nameof(UserRole.Staff));
        DateTimeOffset nowUtc = timeProvider.GetUtcNow();

        return staffUsers
            .OrderByDescending(u => u.CreatedAtUtc)
            .Select(u => new StaffAccountDto(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                u.PhoneNumber ?? string.Empty,
                u.LockoutEnd.HasValue && u.LockoutEnd.Value > nowUtc,
                u.CreatedAtUtc))
            .ToList();
    }

    public async Task<Result<StaffAccountDto>> CreateStaffAccountAsync(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();
        ApplicationUser? existing = await userManager.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            return Result.Failure<StaffAccountDto>(
                Error.Conflict("auth.email.exists", "Email đã được sử dụng."));
        }

        DateTimeOffset nowUtc = timeProvider.GetUtcNow();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = fullName.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            EmailConfirmed = true,
            CreatedAtUtc = nowUtc
        };

        IdentityResult createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            string message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return Result.Failure<StaffAccountDto>(
                Error.Validation("staff.create.failed", message));
        }

        await userManager.AddToRoleAsync(user, nameof(UserRole.Staff));

        return Result.Success(new StaffAccountDto(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            IsLockedOut: false,
            user.CreatedAtUtc));
    }

    public async Task<Result> SetUserLockoutAsync(
        Guid userId,
        bool isLockedOut,
        CancellationToken cancellationToken)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("staff.not_found", "Không tìm thấy tài khoản nhân viên."));
        }

        DateTimeOffset? lockoutEnd = isLockedOut ? DateTimeOffset.MaxValue : null;
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, lockoutEnd);
        return Result.Success();
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        DateTimeOffset nowUtc = timeProvider.GetUtcNow();
        IList<string> roles = await userManager.GetRolesAsync(user);

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ];

        foreach (string role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        byte[] keyBytes = Encoding.UTF8.GetBytes(_jwtOptions.SecretKey);
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        DateTimeOffset accessExpiresAt = nowUtc.AddMinutes(_jwtOptions.AccessTokenMinutes);

        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: nowUtc.UtcDateTime,
            expires: accessExpiresAt.UtcDateTime,
            signingCredentials: credentials);

        string accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        string rawRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(rawRefreshToken),
            CreatedAtUtc = nowUtc,
            ExpiresAtUtc = nowUtc.AddDays(_jwtOptions.RefreshTokenDays)
        };

        dbContext.RefreshTokens.Add(refreshEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new AuthResponse(
            accessToken,
            accessExpiresAt,
            rawRefreshToken,
            new AuthUserInfo(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.PhoneNumber ?? string.Empty,
                roles.ToArray())));
    }

    private static string HashToken(string token)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hashBytes);
    }
}
