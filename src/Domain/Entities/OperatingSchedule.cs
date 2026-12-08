using SportHub.Domain.Common;

namespace SportHub.Domain.Entities;

/// <summary>
/// Daily operating hours for a court.
/// </summary>
public sealed class OperatingSchedule : BaseEntity
{
    private OperatingSchedule()
    {
    }

    internal OperatingSchedule(
        Guid courtId,
        DayOfWeek dayOfWeek,
        TimeOnly openTime,
        TimeOnly closeTime,
        bool isClosed)
    {
        CourtId = courtId;
        DayOfWeek = dayOfWeek;
        OpenTime = openTime;
        CloseTime = closeTime;
        IsClosed = isClosed;
    }

    public Guid CourtId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly OpenTime { get; private set; }

    public TimeOnly CloseTime { get; private set; }

    public bool IsClosed { get; private set; }

    internal void Update(TimeOnly openTime, TimeOnly closeTime, bool isClosed)
    {
        OpenTime = openTime;
        CloseTime = closeTime;
        IsClosed = isClosed;
    }
}
