using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Bookings;
using SportHub.Domain.Enums;

namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Read-only projection queries for customer bookings, staff operations, and admin reports.
/// </summary>
public interface IBookingQueries
{
    Task<PagedResult<BookingSummaryDto>> GetMyBookingsAsync(
        Guid customerId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<BookingDetailDto?> GetBookingDetailAsync(Guid bookingId, CancellationToken cancellationToken);

    Task<PagedResult<StaffBookingSummaryDto>> GetStaffBookingsAsync(
        BookingStatus? status,
        DateOnly? date,
        Guid? courtId,
        string? search,
        bool onlyPendingChanges,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<AdminReportSummaryDto> GetAdminReportSummaryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken);
}
