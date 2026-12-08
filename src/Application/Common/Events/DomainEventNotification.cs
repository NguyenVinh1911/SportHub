using MediatR;
using SportHub.Domain.Common;

namespace SportHub.Application.Common.Events;

/// <summary>
/// Wraps a pure domain event so Application handlers can subscribe via MediatR without polluting Domain.
/// </summary>
public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;
