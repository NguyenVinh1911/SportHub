using MediatR;

namespace SportHub.Application.Common.Messaging;

/// <summary>
/// Marker interface for state-mutating commands that execute inside a transaction.
/// </summary>
public interface ICommand<out TResponse> : IRequest<TResponse>, ITransactionalRequest;

/// <summary>
/// Non-generic marker for transaction behavior detection.
/// </summary>
public interface ITransactionalRequest;
