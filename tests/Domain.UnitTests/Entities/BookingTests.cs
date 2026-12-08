using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Domain.UnitTests.Entities;

public sealed class BookingTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 8, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_DefaultCodBooking_StartsAsPendingConfirmationWithNoExpiry()
    {
        Result<Booking> result = Booking.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 10),
            new TimeOnly(18, 0),
            new TimeOnly(19, 30),
            PaymentMethod.Cod,
            [
                (new TimeOnly(18, 0), 225000m),
                (new TimeOnly(18, 30), 225000m),
                (new TimeOnly(19, 0), 225000m)
            ],
            [
                (Guid.NewGuid(), "Thuê áo bib", "Bộ", 20000m, 2)
            ],
            promotionId: null,
            promotionCodeSnapshot: null,
            discountAmount: 45000m,
            note: "Cần 2 bộ áo",
            idempotencyKey: "key-1",
            NowUtc);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(BookingStatus.PendingConfirmation);
        result.Value.PaymentExpiresAtUtc.Should().BeNull();
        result.Value.CourtAmount.Should().Be(675000m);
        result.Value.ServicesAmount.Should().Be(40000m);
        result.Value.DiscountAmount.Should().Be(45000m);
        result.Value.TotalAmount.Should().Be(670000m);
        result.Value.Slots.Should().HaveCount(3);
        result.Value.Slots.Should().AllSatisfy(s => s.IsActive.Should().BeTrue());
    }

    [Fact]
    public void Create_LessThan60Minutes_ReturnsValidationFailure()
    {
        Result<Booking> result = Booking.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 10),
            new TimeOnly(18, 0),
            new TimeOnly(18, 30),
            PaymentMethod.Cod,
            [(new TimeOnly(18, 0), 200000m)],
            [],
            null,
            null,
            0m,
            null,
            null,
            NowUtc);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("booking.duration.invalid");
    }

    [Fact]
    public void Reject_PendingConfirmationBooking_ReleasesSlots()
    {
        Booking booking = Booking.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 10),
            new TimeOnly(18, 0),
            new TimeOnly(19, 0),
            PaymentMethod.Cod,
            [(new TimeOnly(18, 0), 200000m), (new TimeOnly(18, 30), 200000m)],
            [],
            null,
            null,
            0m,
            null,
            null,
            NowUtc).Value;

        Result rejectResult = booking.Reject("staff-1", NowUtc.AddMinutes(5), "Sân bảo trì đột xuất");

        rejectResult.IsSuccess.Should().BeTrue();
        booking.Status.Should().Be(BookingStatus.Rejected);
        booking.Slots.Should().AllSatisfy(s => s.IsActive.Should().BeFalse());
    }

    [Theory]
    [InlineData(25, 100)]
    [InlineData(10, 50)]
    [InlineData(2, 0)]
    public void CalculateRefundPercent_MatchesPolicyThresholds(int hoursBeforeStart, decimal expectedPercent)
    {
        // Slot at 2026-12-10 18:00 +07:00 = 2026-12-10 11:00 UTC
        Booking booking = Booking.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 10),
            new TimeOnly(18, 0),
            new TimeOnly(19, 0),
            PaymentMethod.Online,
            [(new TimeOnly(18, 0), 200000m), (new TimeOnly(18, 30), 200000m)],
            [],
            null,
            null,
            0m,
            null,
            null,
            NowUtc).Value;

        DateTimeOffset startUtc = new(2026, 12, 10, 11, 0, 0, TimeSpan.Zero);
        decimal refund = booking.CalculateRefundPercent(startUtc.AddHours(-hoursBeforeStart));

        refund.Should().Be(expectedPercent);
    }
}
