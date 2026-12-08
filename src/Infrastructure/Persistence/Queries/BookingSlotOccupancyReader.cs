using Microsoft.EntityFrameworkCore;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads active BookingSlots joined with Booking status to surface Held vs Booked slots.
/// </summary>
public sealed class BookingSlotOccupancyReader(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : ICourtSlotOccupancyReader
{
    public async Task<IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus>> GetOccupiedSlotsAsync(
        Guid courtId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        DateTimeOffset utcNow = timeProvider.GetUtcNow();

        var activeSlots = await (
            from s in dbContext.BookingSlots.AsNoTracking()
            join b in dbContext.Bookings.AsNoTracking() on s.BookingId equals b.Id
            where s.CourtId == courtId && s.SlotDate == date && s.IsActive
            select new
            {
                s.StartTime,
                b.Status,
                b.PaymentExpiresAtUtc
            })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<TimeOnly, SlotAvailabilityStatus>();
        foreach (var item in activeSlots)
        {
            if (item.Status == BookingStatus.PendingPayment)
            {
                if (!item.PaymentExpiresAtUtc.HasValue || item.PaymentExpiresAtUtc.Value > utcNow)
                {
                    result[item.StartTime] = SlotAvailabilityStatus.Held;
                }
            }
            else if (item.Status is BookingStatus.PendingConfirmation or BookingStatus.Confirmed or BookingStatus.CheckedIn or BookingStatus.Completed)
            {
                result[item.StartTime] = SlotAvailabilityStatus.Booked;
            }
        }

        return result;
    }
}
