using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.ValueObjects;

namespace SportHub.Domain.UnitTests.ValueObjects;

public sealed class TimeRangeTests
{
    [Fact]
    public void Create_ValidHalfHourAlignedRange_Succeeds()
    {
        Result<TimeRange> result = TimeRange.Create(new TimeOnly(17, 30), new TimeOnly(19, 0));

        result.IsSuccess.Should().BeTrue();
        result.Value.DurationMinutes.Should().Be(90);
    }

    [Theory]
    [InlineData(17, 15, 18, 0)]
    [InlineData(18, 0, 18, 20)]
    [InlineData(18, 0, 18, 0)]
    [InlineData(19, 0, 18, 0)]
    public void Create_InvalidAlignmentOrOrder_ReturnsFailure(int sh, int sm, int eh, int em)
    {
        Result<TimeRange> result = TimeRange.Create(new TimeOnly(sh, sm), new TimeOnly(eh, em));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Overlaps_AdjacentRanges_ReturnsFalse()
    {
        TimeRange first = TimeRange.Create(new TimeOnly(6, 0), new TimeOnly(17, 0)).Value;
        TimeRange second = TimeRange.Create(new TimeOnly(17, 0), new TimeOnly(22, 0)).Value;

        first.Overlaps(second).Should().BeFalse();
    }
}
