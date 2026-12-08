namespace SportHub.Application.Features.Venues.Queries.GetVenues;

public sealed record VenueSummaryDto(
    Guid Id,
    string Name,
    string Address,
    string District,
    string? Description,
    string? PhoneNumber,
    int ActiveCourtCount);
