using FluentAssertions;
using NSubstitute;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.UnitTests.Features.Courts;

public sealed class GetCourtAvailabilityQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExistingCourt_BuildsSlotsWithPricingMaintenanceAndOccupancy()
    {
        Guid courtId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 10);

        ICourtCatalogQueries catalogQueries = Substitute.For<ICourtCatalogQueries>();
        ICourtSlotOccupancyReader occupancyReader = Substitute.For<ICourtSlotOccupancyReader>();

        var source = new CourtAvailabilitySource(
            courtId,
            "Sân 7A",
            "Cụm Q.10",
            SportType.Football7,
            CourtStatus.Available,
            30,
            new OperatingScheduleDto(DayOfWeek.Thursday, new TimeOnly(17, 0), new TimeOnly(19, 0), IsClosed: false),
            [
                new PricingRuleDto(DayType.Weekday, new TimeOnly(17, 0), new TimeOnly(22, 0), 400000m)
            ],
            [
                // 18:00 - 18:30 local (+07:00) in UTC is 11:00 - 11:30
                new MaintenanceWindowDto(
                    new DateTimeOffset(2026, 12, 10, 11, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 12, 10, 11, 30, 0, TimeSpan.Zero),
                    "Bảo trì đèn")
            ]);

        catalogQueries.GetCourtAvailabilitySourceAsync(courtId, date, Arg.Any<CancellationToken>())
            .Returns(source);

        occupancyReader.GetOccupiedSlotsAsync(courtId, date, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<TimeOnly, SlotAvailabilityStatus>
            {
                [new TimeOnly(17, 30)] = SlotAvailabilityStatus.Booked
            });

        var handler = new GetCourtAvailabilityQueryHandler(catalogQueries, occupancyReader);

        Result<CourtAvailabilityDto> result = await handler.Handle(
            new GetCourtAvailabilityQuery(courtId, date),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Slots.Should().HaveCount(4);

        result.Value.Slots[0].Should().Be(
            new CourtSlotDto(new TimeOnly(17, 0), new TimeOnly(17, 30), SlotAvailabilityStatus.Available, 200000m));
        result.Value.Slots[1].Should().Be(
            new CourtSlotDto(new TimeOnly(17, 30), new TimeOnly(18, 0), SlotAvailabilityStatus.Booked, 200000m));
        result.Value.Slots[2].Should().Be(
            new CourtSlotDto(new TimeOnly(18, 0), new TimeOnly(18, 30), SlotAvailabilityStatus.Maintenance, 200000m));
        result.Value.Slots[3].Should().Be(
            new CourtSlotDto(new TimeOnly(18, 30), new TimeOnly(19, 0), SlotAvailabilityStatus.Available, 200000m));
    }

    [Fact]
    public async Task Handle_UnknownCourt_ReturnsNotFound()
    {
        ICourtCatalogQueries catalogQueries = Substitute.For<ICourtCatalogQueries>();
        ICourtSlotOccupancyReader occupancyReader = Substitute.For<ICourtSlotOccupancyReader>();

        catalogQueries.GetCourtAvailabilitySourceAsync(Arg.Any<Guid>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns((CourtAvailabilitySource?)null);

        var handler = new GetCourtAvailabilityQueryHandler(catalogQueries, occupancyReader);

        Result<CourtAvailabilityDto> result = await handler.Handle(
            new GetCourtAvailabilityQuery(Guid.NewGuid(), new DateOnly(2026, 12, 10)),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
