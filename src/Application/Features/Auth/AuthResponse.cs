namespace SportHub.Application.Features.Auth;

/// <summary>
/// Authentication payload returned after successful registration, login, or token refresh.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    AuthUserInfo User);

/// <summary>
/// Public profile summary embedded in authentication responses.
/// </summary>
public sealed record AuthUserInfo(
    Guid Id,
    string FullName,
    string Email,
    string PhoneNumber,
    IReadOnlyCollection<string> Roles);
