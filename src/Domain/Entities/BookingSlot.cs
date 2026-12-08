using SportHub.Domain.Common;

namespace SportHub.Domain.Entities;

/// <summary>
/// Discrete reserved time slot belonging to a booking, protected by a filtered unique DB index.
/// </summary>
public sealed class BookingSlot : BaseEntity
{
    private BookingSlot()
    {
    }

    internal BookingSlot(
        Guid bookingId,
        Guid courtId,
        DateOnly slotDate,
        TimeOnly startTime,
        decimal unitPrice)
    {
        BookingId = bookingId;
        CourtId = courtId;
        SlotDate = slotDate;
        StartTime = startTime;
        UnitPrice = decimal.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
        IsActive = true;
    }

    public Guid BookingId { get; private set; }

    public Guid CourtId { get; private set; }

    public DateOnly SlotDate { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public decimal UnitPrice { get; private set; }

    public bool IsActive { get; private set; } = true;

    internal void Deactivate()
    {
        IsActive = false;
    }
}
