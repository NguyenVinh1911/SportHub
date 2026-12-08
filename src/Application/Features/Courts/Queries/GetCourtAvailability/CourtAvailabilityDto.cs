using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Courts.Queries.GetCourtAvailability;

public sealed record MaintenanceWindowDto(
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string Reason);

public sealed record CourtAvailabilitySource(
    Guid CourtId,
    string CourtName,
    string VenueName,
    SportType SportType,
    CourtStatus CourtStatus,
    int SlotMinutes,
    OperatingScheduleDto? ScheduleForDay,
    IReadOnlyList<PricingRuleDto> PricingRulesForDayType,
    IReadOnlyList<MaintenanceWindowDto> MaintenanceBlocks);

public sealed record CourtSlotDto(
    TimeOnly StartTime,
    TimeOnly EndTime,
    SlotAvailabilityStatus Status,
    decimal Price);

public sealed record CourtAvailabilityDto(
    Guid CourtId,
    string CourtName,
    string VenueName,
    SportType SportType,
    CourtStatus CourtStatus,
    int SlotMinutes,
    DateOnly Date,
    bool IsClosed,
    TimeOnly? OpenTime,
    TimeOnly? CloseTime,
    IReadOnlyList<CourtSlotDto> Slots);
