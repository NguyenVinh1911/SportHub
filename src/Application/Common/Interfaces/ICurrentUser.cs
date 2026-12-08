namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Abstraction for the currently authenticated caller populated from HTTP/JWT context.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    string? Email { get; }

    bool IsAuthenticated { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsInRole(string role);
}
