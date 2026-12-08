using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence.Queries;

/// <summary>
/// Default occupancy reader used until BookingSlots persistence is introduced in Slice 3.
/// </summary>
public sealed class NullCourtSlotOccupancyReader : ICourtSlotOccupancyReader
{
    private static readonly IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus> Empty =
        new Dictionary<TimeOnly, SlotAvailabilityStatus>();

    public Task<IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus>> GetOccupiedSlotsAsync(
        Guid courtId,
        DateOnly date,
        CancellationToken cancellationToken) =>
        Task.FromResult(Empty);
}
