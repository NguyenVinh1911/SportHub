using Microsoft.EntityFrameworkCore;
using Npgsql;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence.Repositories;

public sealed class BookingRepository(ApplicationDbContext dbContext) : IBookingRepository
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public Task<Booking?> FindByIdempotencyKeyAsync(
        Guid customerId,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        dbContext.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.CustomerId == customerId && b.IdempotencyKey == idempotencyKey,
                cancellationToken);

    public Task<Court?> GetCourtForBookingAsync(Guid courtId, CancellationToken cancellationToken) =>
        dbContext.Courts
            .Include(c => c.OperatingSchedules)
            .Include(c => c.PricingRules)
            .Include(c => c.MaintenanceBlocks)
            .FirstOrDefaultAsync(c => c.Id == courtId, cancellationToken);

    public async Task<IReadOnlyList<AddOnService>> GetAddOnServicesByIdsAsync(
        IReadOnlyCollection<Guid> serviceIds,
        CancellationToken cancellationToken) =>
        await dbContext.AddOnServices
            .AsNoTracking()
            .Where(s => serviceIds.Contains(s.Id) && s.IsActive)
            .ToListAsync(cancellationToken);

    public Task<Promotion?> GetPromotionByCodeAsync(string code, CancellationToken cancellationToken) =>
        dbContext.Promotions.FirstOrDefaultAsync(p => p.Code == code, cancellationToken);

    public Task<Promotion?> GetPromotionByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Promotions.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> HasActiveSlotConflictAsync(
        Guid courtId,
        DateOnly slotDate,
        IReadOnlyCollection<TimeOnly> slotStarts,
        Guid? excludeBookingId,
        CancellationToken cancellationToken) =>
        dbContext.BookingSlots
            .AsNoTracking()
            .AnyAsync(
                s => s.CourtId == courtId &&
                     s.SlotDate == slotDate &&
                     s.IsActive &&
                     slotStarts.Contains(s.StartTime) &&
                     (!excludeBookingId.HasValue || s.BookingId != excludeBookingId.Value),
                cancellationToken);

    public Task<Booking?> GetBookingByIdWithDetailsAsync(Guid bookingId, CancellationToken cancellationToken) =>
        dbContext.Bookings
            .Include(b => b.Slots)
            .Include(b => b.ServiceItems)
            .Include(b => b.ChangeRequests)
            .Include(b => b.StatusHistories)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);

    public async Task AddBookingAsync(Booking booking, CancellationToken cancellationToken) =>
        await dbContext.Bookings.AddAsync(booking, cancellationToken);

    public async Task AddPaymentTransactionAsync(PaymentTransaction transaction, CancellationToken cancellationToken) =>
        await dbContext.PaymentTransactions.AddAsync(transaction, cancellationToken);

    public Task<PaymentTransaction?> GetLatestPaymentByBookingIdAsync(
        Guid bookingId,
        CancellationToken cancellationToken) =>
        dbContext.PaymentTransactions
            .Where(p => p.BookingId == bookingId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PaymentTransaction?> GetPaymentByGatewayRefAsync(
        string gatewayRef,
        CancellationToken cancellationToken) =>
        dbContext.PaymentTransactions
            .FirstOrDefaultAsync(p => p.GatewayRef == gatewayRef, cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(
        DateTimeOffset utcNow,
        int batchSize,
        CancellationToken cancellationToken) =>
        await dbContext.Bookings
            .Include(b => b.Slots)
            .Where(b =>
                b.Status == BookingStatus.PendingPayment &&
                b.PaymentExpiresAtUtc != null &&
                b.PaymentExpiresAtUtc <= utcNow)
            .OrderBy(b => b.PaymentExpiresAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetAffectedActiveBookingsAsync(
        Guid courtId,
        DateOnly? onOrAfterDate,
        DateTimeOffset? windowStartUtc,
        DateTimeOffset? windowEndUtc,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Bookings
            .Include(b => b.Slots)
            .Include(b => b.StatusHistories)
            .Where(b =>
                b.CourtId == courtId &&
                (b.Status == BookingStatus.PendingConfirmation ||
                 b.Status == BookingStatus.PendingPayment ||
                 b.Status == BookingStatus.Confirmed));

        if (onOrAfterDate.HasValue)
        {
            query = query.Where(b => b.SlotDate >= onOrAfterDate.Value);
        }

        List<Booking> candidates = await query.ToListAsync(cancellationToken);
        if (!windowStartUtc.HasValue || !windowEndUtc.HasValue)
        {
            return candidates;
        }

        return candidates.Where(b =>
        {
            DateTimeOffset bookingStartUtc = new DateTimeOffset(b.SlotDate.ToDateTime(b.StartTime), VietnamOffset).ToUniversalTime();
            DateTimeOffset bookingEndUtc = new DateTimeOffset(b.SlotDate.ToDateTime(b.EndTime), VietnamOffset).ToUniversalTime();
            return bookingStartUtc < windowEndUtc.Value && windowStartUtc.Value < bookingEndUtc;
        }).ToList();
    }

    public bool IsUniqueSlotConstraintViolation(Exception exception) =>
        exception is DbUpdateException dbEx &&
        dbEx.InnerException is PostgresException pgEx &&
        pgEx.SqlState == PostgresErrorCodes.UniqueViolation;

    public bool IsConcurrencyConflict(Exception exception) =>
        exception is DbUpdateConcurrencyException;
}
