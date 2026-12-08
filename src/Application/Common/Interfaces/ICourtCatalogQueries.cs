using SportHub.Application.Common.Models;
using SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Application.Features.Courts.Queries.GetCourts;
using SportHub.Application.Features.Venues.Queries.GetVenues;
using SportHub.Domain.Enums;

namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Read-only projection queries for venues, courts, pricing, schedules, and add-on services.
/// </summary>
public interface ICourtCatalogQueries
{
    Task<PagedResult<VenueSummaryDto>> GetVenuesAsync(
        string? district,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetDistrictsAsync(CancellationToken cancellationToken);

    Task<PagedResult<CourtSummaryDto>> GetCourtsAsync(
        Guid? venueId,
        string? district,
        SportType? sportType,
        DateOnly? date,
        TimeOnly? fromTime,
        TimeOnly? toTime,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<CourtDetailDto?> GetCourtByIdAsync(Guid courtId, CancellationToken cancellationToken);

    Task<CourtAvailabilitySource?> GetCourtAvailabilitySourceAsync(
        Guid courtId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AddOnServiceDto>> GetActiveAddOnServicesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Supplies occupied slot statuses (Held/Booked) from active bookings for a court on a specific date.
/// </summary>
public interface ICourtSlotOccupancyReader
{
    Task<IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus>> GetOccupiedSlotsAsync(
        Guid courtId,
        DateOnly date,
        CancellationToken cancellationToken);
}
