using SportHub.Domain.Entities;

namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Aggregate persistence operations for bookings, promotions, and payment transactions.
/// </summary>
public interface IBookingRepository
{
    Task<Booking?> FindByIdempotencyKeyAsync(
        Guid customerId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<Court?> GetCourtForBookingAsync(Guid courtId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AddOnService>> GetAddOnServicesByIdsAsync(
        IReadOnlyCollection<Guid> serviceIds,
        CancellationToken cancellationToken);

    Task<Promotion?> GetPromotionByCodeAsync(string code, CancellationToken cancellationToken);

    Task<Promotion?> GetPromotionByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> HasActiveSlotConflictAsync(
        Guid courtId,
        DateOnly slotDate,
        IReadOnlyCollection<TimeOnly> slotStarts,
        Guid? excludeBookingId,
        CancellationToken cancellationToken);

    Task<Booking?> GetBookingByIdWithDetailsAsync(Guid bookingId, CancellationToken cancellationToken);

    Task AddBookingAsync(Booking booking, CancellationToken cancellationToken);

    Task AddPaymentTransactionAsync(PaymentTransaction transaction, CancellationToken cancellationToken);

    Task<PaymentTransaction?> GetLatestPaymentByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken);

    Task<PaymentTransaction?> GetPaymentByGatewayRefAsync(string gatewayRef, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(
        DateTimeOffset utcNow,
        int batchSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> GetAffectedActiveBookingsAsync(
        Guid courtId,
        DateOnly? onOrAfterDate,
        DateTimeOffset? windowStartUtc,
        DateTimeOffset? windowEndUtc,
        CancellationToken cancellationToken);

    bool IsUniqueSlotConstraintViolation(Exception exception);

    bool IsConcurrencyConflict(Exception exception);
}
