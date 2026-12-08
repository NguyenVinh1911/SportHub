using Microsoft.EntityFrameworkCore;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Bookings;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence.Queries;

public sealed class BookingQueries(ApplicationDbContext dbContext) : IBookingQueries
{
    public async Task<PagedResult<BookingSummaryDto>> GetMyBookingsAsync(
        Guid customerId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query =
            from b in dbContext.Bookings.AsNoTracking()
            join c in dbContext.Courts.IgnoreQueryFilters().AsNoTracking() on b.CourtId equals c.Id
            join v in dbContext.Venues.IgnoreQueryFilters().AsNoTracking() on c.VenueId equals v.Id
            where b.CustomerId == customerId
            select new { Booking = b, Court = c, Venue = v };

        if (status.HasValue)
        {
            query = query.Where(x => x.Booking.Status == status.Value);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<BookingSummaryDto> items = await query
            .OrderByDescending(x => x.Booking.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new BookingSummaryDto(
                x.Booking.Id,
                x.Booking.BookingCode,
                x.Court.Id,
                x.Court.Name,
                x.Venue.Name,
                x.Venue.District,
                x.Court.SportType,
                x.Booking.SlotDate,
                x.Booking.StartTime,
                x.Booking.EndTime,
                x.Booking.Status,
                x.Booking.PaymentMethod,
                dbContext.PaymentTransactions
                    .Where(p => p.BookingId == x.Booking.Id)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .Select(p => (PaymentStatus?)p.Status)
                    .FirstOrDefault(),
                x.Booking.TotalAmount,
                x.Booking.PaymentExpiresAtUtc,
                x.Booking.RescheduleCount,
                x.Booking.ChangeRequests.Any(r => r.Status == ChangeRequestStatus.Pending),
                x.Booking.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<BookingSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<BookingDetailDto?> GetBookingDetailAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var row = await (
            from b in dbContext.Bookings.AsNoTracking()
            join u in dbContext.Users.AsNoTracking() on b.CustomerId equals u.Id
            join c in dbContext.Courts.IgnoreQueryFilters().AsNoTracking() on b.CourtId equals c.Id
            join v in dbContext.Venues.IgnoreQueryFilters().AsNoTracking() on c.VenueId equals v.Id
            where b.Id == bookingId
            select new
            {
                b.Id,
                b.BookingCode,
                b.CustomerId,
                CustomerName = u.FullName,
                CustomerPhone = u.PhoneNumber ?? string.Empty,
                CourtId = c.Id,
                CourtName = c.Name,
                VenueName = v.Name,
                VenueAddress = v.Address,
                c.SportType,
                b.SlotDate,
                b.StartTime,
                b.EndTime,
                b.Status,
                b.PaymentMethod,
                PaymentStatus = dbContext.PaymentTransactions
                    .Where(p => p.BookingId == b.Id)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .Select(p => (PaymentStatus?)p.Status)
                    .FirstOrDefault(),
                b.CourtAmount,
                b.ServicesAmount,
                b.DiscountAmount,
                b.TotalAmount,
                b.PromotionCodeSnapshot,
                b.PaymentExpiresAtUtc,
                b.RescheduleCount,
                b.Note,
                b.CreatedAtUtc,
                Slots = b.Slots
                    .OrderBy(s => s.StartTime)
                    .Select(s => new BookingSlotSummaryDto(s.StartTime, s.UnitPrice, s.IsActive))
                    .ToList(),
                ServiceItems = b.ServiceItems
                    .Select(i => new BookingServiceItemDto(
                        i.AddOnServiceId,
                        i.ServiceNameSnapshot,
                        i.UnitLabelSnapshot,
                        i.UnitPriceSnapshot,
                        i.Quantity))
                    .ToList(),
                ChangeRequests = b.ChangeRequests
                    .OrderByDescending(r => r.CreatedAtUtc)
                    .Select(r => new BookingChangeRequestDto(
                        r.Id,
                        r.Type,
                        r.TargetDate,
                        r.TargetStartTime,
                        r.TargetEndTime,
                        r.Reason,
                        r.RefundPercent,
                        r.Status,
                        r.StaffNote,
                        r.CreatedAtUtc,
                        r.HandledAtUtc))
                    .ToList(),
                StatusHistories = b.StatusHistories
                    .OrderBy(h => h.ChangedAtUtc)
                    .Select(h => new BookingStatusHistoryDto(
                        h.FromStatus,
                        h.ToStatus,
                        h.Note,
                        h.ChangedAtUtc))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new BookingDetailDto(
            row.Id,
            row.BookingCode,
            row.CustomerId,
            row.CustomerName,
            MaskPhone(row.CustomerPhone),
            row.CourtId,
            row.CourtName,
            row.VenueName,
            row.VenueAddress,
            row.SportType,
            row.SlotDate,
            row.StartTime,
            row.EndTime,
            row.Status,
            row.PaymentMethod,
            row.PaymentStatus,
            row.CourtAmount,
            row.ServicesAmount,
            row.DiscountAmount,
            row.TotalAmount,
            row.PromotionCodeSnapshot,
            row.PaymentExpiresAtUtc,
            row.RescheduleCount,
            row.Note,
            row.CreatedAtUtc,
            row.Slots,
            row.ServiceItems,
            row.ChangeRequests,
            row.StatusHistories);
    }

    public async Task<PagedResult<StaffBookingSummaryDto>> GetStaffBookingsAsync(
        BookingStatus? status,
        DateOnly? date,
        Guid? courtId,
        string? search,
        bool onlyPendingChanges,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query =
            from b in dbContext.Bookings.AsNoTracking()
            join u in dbContext.Users.AsNoTracking() on b.CustomerId equals u.Id
            join c in dbContext.Courts.IgnoreQueryFilters().AsNoTracking() on b.CourtId equals c.Id
            join v in dbContext.Venues.IgnoreQueryFilters().AsNoTracking() on c.VenueId equals v.Id
            select new { Booking = b, User = u, Court = c, Venue = v };

        if (status.HasValue)
        {
            query = query.Where(x => x.Booking.Status == status.Value);
        }

        if (date.HasValue)
        {
            query = query.Where(x => x.Booking.SlotDate == date.Value);
        }

        if (courtId.HasValue)
        {
            query = query.Where(x => x.Booking.CourtId == courtId.Value);
        }

        if (onlyPendingChanges)
        {
            query = query.Where(x => x.Booking.ChangeRequests.Any(r => r.Status == ChangeRequestStatus.Pending));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Booking.BookingCode.ToLower().Contains(term) ||
                x.User.FullName.ToLower().Contains(term) ||
                x.Court.Name.ToLower().Contains(term));
        }

        int totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(x => x.Booking.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Booking.Id,
                x.Booking.BookingCode,
                CustomerName = x.User.FullName,
                CustomerPhone = x.User.PhoneNumber ?? string.Empty,
                CourtId = x.Court.Id,
                CourtName = x.Court.Name,
                VenueName = x.Venue.Name,
                x.Court.SportType,
                x.Booking.SlotDate,
                x.Booking.StartTime,
                x.Booking.EndTime,
                x.Booking.Status,
                x.Booking.PaymentMethod,
                PaymentStatus = dbContext.PaymentTransactions
                    .Where(p => p.BookingId == x.Booking.Id)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .Select(p => (PaymentStatus?)p.Status)
                    .FirstOrDefault(),
                x.Booking.TotalAmount,
                x.Booking.PaymentExpiresAtUtc,
                PendingChangeRequest = x.Booking.ChangeRequests
                    .Where(r => r.Status == ChangeRequestStatus.Pending)
                    .OrderByDescending(r => r.CreatedAtUtc)
                    .Select(r => new BookingChangeRequestDto(
                        r.Id,
                        r.Type,
                        r.TargetDate,
                        r.TargetStartTime,
                        r.TargetEndTime,
                        r.Reason,
                        r.RefundPercent,
                        r.Status,
                        r.StaffNote,
                        r.CreatedAtUtc,
                        r.HandledAtUtc))
                    .FirstOrDefault(),
                x.Booking.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        List<StaffBookingSummaryDto> items = rows.Select(r => new StaffBookingSummaryDto(
            r.Id,
            r.BookingCode,
            r.CustomerName,
            MaskPhone(r.CustomerPhone),
            r.CourtId,
            r.CourtName,
            r.VenueName,
            r.SportType,
            r.SlotDate,
            r.StartTime,
            r.EndTime,
            r.Status,
            r.PaymentMethod,
            r.PaymentStatus,
            r.TotalAmount,
            r.PaymentExpiresAtUtc,
            r.PendingChangeRequest,
            r.CreatedAtUtc)).ToList();

        return new PagedResult<StaffBookingSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<AdminReportSummaryDto> GetAdminReportSummaryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var query =
            from b in dbContext.Bookings.AsNoTracking()
            join c in dbContext.Courts.IgnoreQueryFilters().AsNoTracking() on b.CourtId equals c.Id
            join v in dbContext.Venues.IgnoreQueryFilters().AsNoTracking() on c.VenueId equals v.Id
            select new { Booking = b, Court = c, Venue = v };

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.Booking.SlotDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.Booking.SlotDate <= toDate.Value);
        }

        var rows = await query
            .Select(x => new
            {
                x.Booking.CourtId,
                CourtName = x.Court.Name,
                VenueName = x.Venue.Name,
                x.Booking.Status,
                x.Booking.PaymentMethod,
                x.Booking.TotalAmount,
                x.Booking.StartTime,
                x.Booking.EndTime
            })
            .ToListAsync(cancellationToken);

        int totalBookings = rows.Count;
        var revenueEligible = rows
            .Where(r => r.Status is BookingStatus.Confirmed or BookingStatus.CheckedIn or BookingStatus.Completed)
            .ToList();

        int confirmedOrCompleted = revenueEligible.Count;
        int cancelledCount = rows.Count(r => r.Status == BookingStatus.Cancelled);
        int noShowCount = rows.Count(r => r.Status == BookingStatus.NoShow);
        int expiredCount = rows.Count(r => r.Status == BookingStatus.Expired);

        decimal totalRevenue = revenueEligible.Sum(r => r.TotalAmount);
        decimal codRevenue = revenueEligible.Where(r => r.PaymentMethod == PaymentMethod.Cod).Sum(r => r.TotalAmount);
        decimal onlineRevenue = revenueEligible.Where(r => r.PaymentMethod == PaymentMethod.Online).Sum(r => r.TotalAmount);
        decimal totalHours = (decimal)revenueEligible.Sum(r => (r.EndTime - r.StartTime).TotalHours);

        List<CourtRevenueBreakdownDto> topCourts = revenueEligible
            .GroupBy(r => new { r.CourtId, r.CourtName, r.VenueName })
            .Select(g => new CourtRevenueBreakdownDto(
                g.Key.CourtId,
                g.Key.CourtName,
                g.Key.VenueName,
                g.Count(),
                g.Sum(x => x.TotalAmount)))
            .OrderByDescending(c => c.Revenue)
            .Take(10)
            .ToList();

        return new AdminReportSummaryDto(
            totalBookings,
            confirmedOrCompleted,
            cancelledCount,
            noShowCount,
            expiredCount,
            totalRevenue,
            codRevenue,
            onlineRevenue,
            decimal.Round(totalHours, 2, MidpointRounding.AwayFromZero),
            topCourts);
    }

    private static string MaskPhone(string phone) =>
        phone.Length <= 6 ? new string('*', phone.Length) : $"{phone[..3]}***{phone[^3..]}";
}
