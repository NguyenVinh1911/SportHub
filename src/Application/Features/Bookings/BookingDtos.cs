using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings;

public sealed record BookingServiceInput(Guid AddOnServiceId, int Quantity);

public sealed record CreateBookingResponse(
    Guid BookingId,
    string BookingCode,
    BookingStatus Status,
    PaymentMethod PaymentMethod,
    decimal CourtAmount,
    decimal ServicesAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    DateTimeOffset? PaymentExpiresAtUtc,
    string? PaymentUrl);

public sealed record BookingSlotSummaryDto(
    TimeOnly StartTime,
    decimal UnitPrice,
    bool IsActive);

public sealed record BookingServiceItemDto(
    Guid AddOnServiceId,
    string ServiceName,
    string UnitLabel,
    decimal UnitPrice,
    int Quantity);

public sealed record BookingChangeRequestDto(
    Guid Id,
    BookingChangeType Type,
    DateOnly? TargetDate,
    TimeOnly? TargetStartTime,
    TimeOnly? TargetEndTime,
    string Reason,
    decimal RefundPercent,
    ChangeRequestStatus Status,
    string? StaffNote,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? HandledAtUtc);

public sealed record BookingStatusHistoryDto(
    BookingStatus? FromStatus,
    BookingStatus ToStatus,
    string? Note,
    DateTimeOffset ChangedAtUtc);

public sealed record BookingSummaryDto(
    Guid Id,
    string BookingCode,
    Guid CourtId,
    string CourtName,
    string VenueName,
    string District,
    SportType SportType,
    DateOnly SlotDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    BookingStatus Status,
    PaymentMethod PaymentMethod,
    PaymentStatus? PaymentStatus,
    decimal TotalAmount,
    DateTimeOffset? PaymentExpiresAtUtc,
    int RescheduleCount,
    bool HasPendingChangeRequest,
    DateTimeOffset CreatedAtUtc);

public sealed record BookingDetailDto(
    Guid Id,
    string BookingCode,
    Guid CustomerId,
    string CustomerName,
    string CustomerPhoneMasked,
    Guid CourtId,
    string CourtName,
    string VenueName,
    string VenueAddress,
    SportType SportType,
    DateOnly SlotDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    BookingStatus Status,
    PaymentMethod PaymentMethod,
    PaymentStatus? PaymentStatus,
    decimal CourtAmount,
    decimal ServicesAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    string? PromotionCodeSnapshot,
    DateTimeOffset? PaymentExpiresAtUtc,
    int RescheduleCount,
    string? Note,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<BookingSlotSummaryDto> Slots,
    IReadOnlyList<BookingServiceItemDto> ServiceItems,
    IReadOnlyList<BookingChangeRequestDto> ChangeRequests,
    IReadOnlyList<BookingStatusHistoryDto> StatusHistories);

public sealed record StaffBookingSummaryDto(
    Guid Id,
    string BookingCode,
    string CustomerName,
    string CustomerPhoneMasked,
    Guid CourtId,
    string CourtName,
    string VenueName,
    SportType SportType,
    DateOnly SlotDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    BookingStatus Status,
    PaymentMethod PaymentMethod,
    PaymentStatus? PaymentStatus,
    decimal TotalAmount,
    DateTimeOffset? PaymentExpiresAtUtc,
    BookingChangeRequestDto? PendingChangeRequest,
    DateTimeOffset CreatedAtUtc);

public sealed record AffectedBookingDto(
    Guid BookingId,
    string BookingCode,
    string CustomerName,
    string CustomerPhoneMasked,
    DateOnly SlotDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    BookingStatus Status);
