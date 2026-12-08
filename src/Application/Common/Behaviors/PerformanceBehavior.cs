using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using SportHub.Application.Common.Interfaces;

namespace SportHub.Application.Common.Behaviors;

/// <summary>
/// Emits warning logs when a request exceeds the 500ms latency threshold.
/// </summary>
public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
    ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const long SlowRequestThresholdMs = 500;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        long startTimestamp = Stopwatch.GetTimestamp();

        TResponse response = await next();

        TimeSpan elapsed = Stopwatch.GetElapsedTime(startTimestamp);
        if (elapsed.TotalMilliseconds > SlowRequestThresholdMs)
        {
            string requestName = typeof(TRequest).Name;
            string userId = currentUser.UserId?.ToString() ?? "anonymous";

            logger.LogWarning(
                "Slow request detected: {RequestName} took {ElapsedMs}ms for UserId {UserId}",
                requestName,
                (long)elapsed.TotalMilliseconds,
                userId);
        }

        return response;
    }
}
