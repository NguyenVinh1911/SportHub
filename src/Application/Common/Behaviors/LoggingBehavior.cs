using MediatR;
using Microsoft.Extensions.Logging;
using SportHub.Application.Common.Interfaces;

namespace SportHub.Application.Common.Behaviors;

/// <summary>
/// Logs request execution metadata without exposing sensitive request payloads.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        string requestName = typeof(TRequest).Name;
        string userId = currentUser.UserId?.ToString() ?? "anonymous";

        logger.LogInformation("Handling {RequestName} for UserId {UserId}", requestName, userId);

        TResponse response = await next();

        logger.LogInformation("Handled {RequestName} for UserId {UserId}", requestName, userId);

        return response;
    }
}
