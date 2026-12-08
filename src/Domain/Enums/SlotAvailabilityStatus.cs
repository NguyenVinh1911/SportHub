namespace SportHub.Domain.Enums;

/// <summary>
/// Real-time status of an individual court time slot on a given date.
/// </summary>
public enum SlotAvailabilityStatus
{
    Available = 1,
    Held = 2,
    Booked = 3,
    Maintenance = 4
}
