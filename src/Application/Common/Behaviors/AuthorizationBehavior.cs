using System.Reflection;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Security;

namespace SportHub.Application.Common.Behaviors;

/// <summary>
/// Enforces authentication and role checks declared via <see cref="AuthorizeAttribute"/>.
/// </summary>
public sealed class AuthorizationBehavior<TRequest, TResponse>(
    ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        AuthorizeAttribute[] authorizeAttributes = request.GetType()
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .ToArray();

        if (authorizeAttributes.Length == 0)
        {
            return await next();
        }

        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            throw new UnauthorizedAccessException("Bạn cần đăng nhập để thực hiện thao tác này.");
        }

        IEnumerable<AuthorizeAttribute> roleAttributes = authorizeAttributes
            .Where(a => !string.IsNullOrWhiteSpace(a.Roles));

        foreach (AuthorizeAttribute attribute in roleAttributes)
        {
            string[] allowedRoles = attribute.Roles
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (!allowedRoles.Any(currentUser.IsInRole))
            {
                throw new ForbiddenAccessException();
            }
        }

        return await next();
    }
}
