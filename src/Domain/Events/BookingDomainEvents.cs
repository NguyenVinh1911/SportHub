using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Events;

public sealed record BookingCreatedDomainEvent(
    Guid BookingId,
    string BookingCode,
    Guid CustomerId,
    PaymentMethod PaymentMethod,
    DateTimeOffset? PaymentExpiresAtUtc,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record BookingConfirmedDomainEvent(
    Guid BookingId,
    string BookingCode,
    Guid CustomerId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record BookingCancelledDomainEvent(
    Guid BookingId,
    string BookingCode,
    Guid CustomerId,
    decimal RefundPercent,
    string? Reason,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record BookingRescheduledDomainEvent(
    Guid BookingId,
    string BookingCode,
    Guid CustomerId,
    DateOnly NewDate,
    TimeOnly NewStartTime,
    TimeOnly NewEndTime,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
