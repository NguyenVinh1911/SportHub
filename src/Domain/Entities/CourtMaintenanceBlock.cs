using SportHub.Domain.Common;

namespace SportHub.Domain.Entities;

/// <summary>
/// Scheduled maintenance window preventing new bookings on a court.
/// </summary>
public sealed class CourtMaintenanceBlock : BaseAuditableEntity
{
    private CourtMaintenanceBlock()
    {
    }

    internal CourtMaintenanceBlock(
        Guid courtId,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        string reason)
    {
        CourtId = courtId;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        Reason = reason;
        IsActive = true;
    }

    public Guid CourtId { get; private set; }

    public DateTimeOffset StartAtUtc { get; private set; }

    public DateTimeOffset EndAtUtc { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public bool IsActive { get; private set; } = true;

    public void Deactivate()
    {
        IsActive = false;
    }
}
