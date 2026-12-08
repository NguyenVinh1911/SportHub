using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Courts.Queries.GetCourtById;

public sealed record OperatingScheduleDto(
    DayOfWeek DayOfWeek,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool IsClosed);

public sealed record PricingRuleDto(
    DayType DayType,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal PricePerHour);

public sealed record CourtDetailDto(
    Guid Id,
    Guid VenueId,
    string VenueName,
    string VenueAddress,
    string District,
    string? VenuePhoneNumber,
    string Name,
    SportType SportType,
    CourtStatus Status,
    int SlotMinutes,
    string? Description,
    IReadOnlyList<OperatingScheduleDto> OperatingSchedules,
    IReadOnlyList<PricingRuleDto> PricingRules);
