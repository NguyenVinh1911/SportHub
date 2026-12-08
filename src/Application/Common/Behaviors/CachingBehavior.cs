using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using SportHub.Application.Common.Messaging;

namespace SportHub.Application.Common.Behaviors;

/// <summary>
/// Caches responses for queries implementing <see cref="ICacheableQuery{TResponse}"/>.
/// </summary>
public sealed class CachingBehavior<TRequest, TResponse>(
    IDistributedCache? cache = null)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (cache is null || request is not ICacheableQuery<TResponse> cacheableQuery)
        {
            return await next();
        }

        string? cachedJson = await cache.GetStringAsync(cacheableQuery.CacheKey, cancellationToken);
        if (cachedJson is not null)
        {
            TResponse? cachedValue = JsonSerializer.Deserialize<TResponse>(cachedJson);
            if (cachedValue is not null)
            {
                return cachedValue;
            }
        }

        TResponse response = await next();

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = cacheableQuery.Expiration ?? TimeSpan.FromMinutes(2)
        };

        await cache.SetStringAsync(
            cacheableQuery.CacheKey,
            JsonSerializer.Serialize(response),
            options,
            cancellationToken);

        return response;
    }
}
