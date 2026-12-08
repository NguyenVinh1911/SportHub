using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Immutable audit entry recording every booking state transition.
/// </summary>
public sealed class BookingStatusHistory : BaseEntity
{
    private BookingStatusHistory()
    {
    }

    internal BookingStatusHistory(
        Guid bookingId,
        BookingStatus? fromStatus,
        BookingStatus toStatus,
        string? note,
        string? actorId,
        DateTimeOffset changedAtUtc)
    {
        BookingId = bookingId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ActorId = actorId;
        ChangedAtUtc = changedAtUtc;
    }

    public Guid BookingId { get; private set; }

    public BookingStatus? FromStatus { get; private set; }

    public BookingStatus ToStatus { get; private set; }

    public string? Note { get; private set; }

    public string? ActorId { get; private set; }

    public DateTimeOffset ChangedAtUtc { get; private set; }
}
