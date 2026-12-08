using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Hourly pricing rule for a court segmented by weekday/weekend and time window.
/// </summary>
public sealed class PricingRule : BaseEntity
{
    private PricingRule()
    {
    }

    internal PricingRule(
        Guid courtId,
        DayType dayType,
        TimeOnly startTime,
        TimeOnly endTime,
        decimal pricePerHour)
    {
        CourtId = courtId;
        DayType = dayType;
        StartTime = startTime;
        EndTime = endTime;
        PricePerHour = pricePerHour;
    }

    public Guid CourtId { get; private set; }

    public DayType DayType { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public decimal PricePerHour { get; private set; }
}
