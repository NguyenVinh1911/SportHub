using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Domain.UnitTests.Entities;

public sealed class PromotionTests
{
    [Fact]
    public void CalculateDiscountAndConsume_ValidPercentagePromo_AppliesDiscountAndIncrementsUsage()
    {
        DateTimeOffset now = new(2026, 12, 8, 5, 0, 0, TimeSpan.Zero);
        Promotion promo = Promotion.Create(
            "giam10",
            DiscountType.Percentage,
            10m,
            maxUses: 5,
            startAtUtc: now.AddDays(-1),
            endAtUtc: now.AddDays(10),
            minOrderAmount: 100000m).Value;

        Result<decimal> discount = promo.CalculateDiscountAndConsume(450000m, SportType.Football7, now);

        discount.IsSuccess.Should().BeTrue();
        discount.Value.Should().Be(45000m);
        promo.UsedCount.Should().Be(1);
    }

    [Fact]
    public void CalculateDiscountAndConsume_WrongSport_ReturnsValidationFailure()
    {
        DateTimeOffset now = new(2026, 12, 8, 5, 0, 0, TimeSpan.Zero);
        Promotion promo = Promotion.Create(
            "CAULONG20",
            DiscountType.FixedAmount,
            20000m,
            maxUses: 5,
            startAtUtc: now.AddDays(-1),
            endAtUtc: now.AddDays(10),
            applicableSportType: SportType.Badminton).Value;

        Result<decimal> discount = promo.CalculateDiscountAndConsume(300000m, SportType.Football7, now);

        discount.IsFailure.Should().BeTrue();
        discount.Error.Code.Should().Be("promotion.sport_mismatch");
    }
}
