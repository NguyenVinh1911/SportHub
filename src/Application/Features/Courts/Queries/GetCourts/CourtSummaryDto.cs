using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Courts.Queries.GetCourts;

public sealed record CourtSummaryDto(
    Guid Id,
    Guid VenueId,
    string VenueName,
    string VenueAddress,
    string District,
    string Name,
    SportType SportType,
    CourtStatus Status,
    int SlotMinutes,
    string? Description,
    decimal MinPricePerHour,
    decimal MaxPricePerHour);
