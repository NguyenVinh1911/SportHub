namespace SportHub.Infrastructure.Identity;

/// <summary>
/// Strongly typed JWT token settings bound from configuration.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SportHub";

    public string Audience { get; set; } = "SportHub.Client";

    public string SecretKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 30;

    public int RefreshTokenDays { get; set; } = 14;
}
