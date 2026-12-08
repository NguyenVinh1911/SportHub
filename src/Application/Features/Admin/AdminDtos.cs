using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Admin;

public sealed record PromotionDto(
    Guid Id,
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal MinOrderAmount,
    SportType? ApplicableSportType,
    int MaxUses,
    int UsedCount,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    bool IsActive);

public sealed record StaffAccountDto(
    Guid Id,
    string FullName,
    string Email,
    string PhoneNumber,
    bool IsLockedOut,
    DateTimeOffset CreatedAtUtc);

public sealed record AdminAddOnServiceDto(
    Guid Id,
    string Name,
    string? Description,
    string UnitLabel,
    decimal UnitPrice,
    bool IsActive);

public sealed record CourtRevenueBreakdownDto(
    Guid CourtId,
    string CourtName,
    string VenueName,
    int BookingCount,
    decimal Revenue);

public sealed record AdminReportSummaryDto(
    int TotalBookings,
    int ConfirmedOrCompletedCount,
    int CancelledCount,
    int NoShowCount,
    int ExpiredCount,
    decimal TotalRevenue,
    decimal CodRevenue,
    decimal OnlineRevenue,
    decimal TotalBookedHours,
    IReadOnlyList<CourtRevenueBreakdownDto> TopCourts);
