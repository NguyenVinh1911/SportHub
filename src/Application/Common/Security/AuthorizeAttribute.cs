namespace SportHub.Application.Common.Security;

/// <summary>
/// Declares authentication and role requirements on MediatR requests.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class AuthorizeAttribute : Attribute
{
    public string Roles { get; set; } = string.Empty;
}

/// <summary>
/// Thrown when an authenticated caller lacks required role permissions.
/// </summary>
public sealed class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException()
        : base("Bạn không có quyền thực hiện thao tác này.")
    {
    }
}
