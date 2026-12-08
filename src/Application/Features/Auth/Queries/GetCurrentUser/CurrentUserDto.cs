namespace SportHub.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
/// Authenticated user profile DTO returned by /api/v1/auth/me.
/// </summary>
public sealed record CurrentUserDto(
    Guid Id,
    string FullName,
    string Email,
    string PhoneNumber,
    IReadOnlyCollection<string> Roles);
