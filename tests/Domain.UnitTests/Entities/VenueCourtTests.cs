using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Domain.UnitTests.Entities;

public sealed class VenueCourtTests
{
    [Fact]
    public void AddCourt_DuplicateNameInSameVenue_ReturnsConflict()
    {
        Venue venue = Venue.Create("Cụm Q.10", "12 Thành Thái", "Quận 10").Value;
        venue.AddCourt("Sân 7A", SportType.Football7, 30).IsSuccess.Should().BeTrue();

        Result<Court> duplicate = venue.AddCourt("sân 7a", SportType.Football7, 30);

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void AddPricingRule_OverlappingRuleSameDayType_ReturnsConflict()
    {
        Venue venue = Venue.Create("Cụm Q.10", "12 Thành Thái", "Quận 10").Value;
        Court court = venue.AddCourt("Sân 7A", SportType.Football7, 30).Value;
        court.AddPricingRule(DayType.Weekday, new TimeOnly(6, 0), new TimeOnly(17, 0), 300000m).IsSuccess.Should().BeTrue();

        Result<PricingRule> overlap = court.AddPricingRule(
            DayType.Weekday,
            new TimeOnly(16, 30),
            new TimeOnly(21, 0),
            450000m);

        overlap.IsFailure.Should().BeTrue();
        overlap.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void CalculateSlotPrice_WeekdayPeak30MinSlot_ReturnsHalfHourlyPrice()
    {
        Venue venue = Venue.Create("Cụm Q.10", "12 Thành Thái", "Quận 10").Value;
        Court court = venue.AddCourt("Sân 7A", SportType.Football7, 30).Value;
        court.AddPricingRule(DayType.Weekday, new TimeOnly(17, 0), new TimeOnly(22, 0), 450000m);
        court.AddPricingRule(DayType.Weekend, new TimeOnly(6, 0), new TimeOnly(22, 0), 550000m);

        // 2026-12-10 is Thursday
        decimal weekdayPrice = court.CalculateSlotPrice(new DateOnly(2026, 12, 10), new TimeOnly(18, 0));
        // 2026-12-12 is Saturday
        decimal weekendPrice = court.CalculateSlotPrice(new DateOnly(2026, 12, 12), new TimeOnly(18, 0));

        weekdayPrice.Should().Be(225000m);
        weekendPrice.Should().Be(275000m);
    }
}
