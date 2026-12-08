using Microsoft.AspNetCore.Identity;

namespace SportHub.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity user entity for SportHub accounts.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }
}

/// <summary>
/// ASP.NET Core Identity role entity.
/// </summary>
public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string roleName) : base(roleName)
    {
    }
}
