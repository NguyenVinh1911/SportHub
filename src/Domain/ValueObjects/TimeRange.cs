using SportHub.Domain.Common;

namespace SportHub.Domain.ValueObjects;

/// <summary>
/// Half-hour-aligned time interval within a single day where Start is strictly before End.
/// </summary>
public sealed record TimeRange
{
    private TimeRange(TimeOnly start, TimeOnly end)
    {
        Start = start;
        End = end;
    }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public int DurationMinutes => (int)(End - Start).TotalMinutes;

    public static Result<TimeRange> Create(TimeOnly start, TimeOnly end)
    {
        if (!IsAlignedToHalfHour(start) || !IsAlignedToHalfHour(end))
        {
            return Result.Failure<TimeRange>(
                Error.Validation("time_range.alignment", "Khung giờ phải chia hết cho 30 phút."));
        }

        if (start >= end)
        {
            return Result.Failure<TimeRange>(
                Error.Validation("time_range.order", "Giờ bắt đầu phải nhỏ hơn giờ kết thúc."));
        }

        return Result.Success(new TimeRange(start, end));
    }

    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;

    public bool Contains(TimeRange other) => Start <= other.Start && End >= other.End;

    private static bool IsAlignedToHalfHour(TimeOnly value) =>
        value.Second == 0 && value.Millisecond == 0 && value.Microsecond == 0 && value.Minute % 30 == 0;
}
