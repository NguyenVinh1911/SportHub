namespace SportHub.Infrastructure.Identity;

/// <summary>
/// Persisted refresh token metadata storing only the SHA-256 token hash.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public bool IsActive(DateTimeOffset nowUtc) =>
        RevokedAtUtc is null && ExpiresAtUtc > nowUtc;
}
