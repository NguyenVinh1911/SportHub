using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Customer request to cancel or reschedule a confirmed booking, reviewed by Staff.
/// </summary>
public sealed class BookingChangeRequest : BaseAuditableEntity
{
    private BookingChangeRequest()
    {
    }

    internal BookingChangeRequest(
        Guid bookingId,
        BookingChangeType type,
        DateOnly? targetDate,
        TimeOnly? targetStartTime,
        TimeOnly? targetEndTime,
        string reason,
        decimal refundPercent)
    {
        BookingId = bookingId;
        Type = type;
        TargetDate = targetDate;
        TargetStartTime = targetStartTime;
        TargetEndTime = targetEndTime;
        Reason = reason;
        RefundPercent = refundPercent;
        Status = ChangeRequestStatus.Pending;
    }

    public Guid BookingId { get; private set; }

    public BookingChangeType Type { get; private set; }

    public DateOnly? TargetDate { get; private set; }

    public TimeOnly? TargetStartTime { get; private set; }

    public TimeOnly? TargetEndTime { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public decimal RefundPercent { get; private set; }

    public ChangeRequestStatus Status { get; private set; }

    public Guid? HandledBy { get; private set; }

    public DateTimeOffset? HandledAtUtc { get; private set; }

    public string? StaffNote { get; private set; }

    internal void Approve(Guid staffId, DateTimeOffset handledAtUtc, decimal? overrideRefundPercent, string? staffNote)
    {
        Status = ChangeRequestStatus.Approved;
        HandledBy = staffId;
        HandledAtUtc = handledAtUtc;
        if (overrideRefundPercent.HasValue)
        {
            RefundPercent = overrideRefundPercent.Value;
        }
        StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();
    }

    internal void Reject(Guid staffId, DateTimeOffset handledAtUtc, string? staffNote)
    {
        Status = ChangeRequestStatus.Rejected;
        HandledBy = staffId;
        HandledAtUtc = handledAtUtc;
        StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();
    }
}
