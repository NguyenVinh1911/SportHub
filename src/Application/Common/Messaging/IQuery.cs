using MediatR;

namespace SportHub.Application.Common.Messaging;

/// <summary>
/// Marker interface for side-effect-free read queries.
/// </summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;

/// <summary>
/// Optional marker for cacheable read queries.
/// </summary>
public interface ICacheableQuery<out TResponse> : IQuery<TResponse>
{
    string CacheKey { get; }

    TimeSpan? Expiration => TimeSpan.FromMinutes(2);
}
