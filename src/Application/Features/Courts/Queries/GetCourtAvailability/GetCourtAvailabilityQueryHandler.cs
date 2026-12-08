using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Courts.Queries.GetCourtAvailability;

public sealed class GetCourtAvailabilityQueryHandler(
    ICourtCatalogQueries catalogQueries,
    ICourtSlotOccupancyReader slotOccupancyReader)
    : IRequestHandler<GetCourtAvailabilityQuery, Result<CourtAvailabilityDto>>
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<Result<CourtAvailabilityDto>> Handle(
        GetCourtAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        CourtAvailabilitySource? source = await catalogQueries.GetCourtAvailabilitySourceAsync(
            request.CourtId,
            request.Date,
            cancellationToken);

        if (source is null)
        {
            return Result.Failure<CourtAvailabilityDto>(
                Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        if (source.ScheduleForDay is null || source.ScheduleForDay.IsClosed)
        {
            return Result.Success(new CourtAvailabilityDto(
                source.CourtId,
                source.CourtName,
                source.VenueName,
                source.SportType,
                source.CourtStatus,
                source.SlotMinutes,
                request.Date,
                IsClosed: true,
                OpenTime: null,
                CloseTime: null,
                Slots: []));
        }

        IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus> occupiedSlots =
            await slotOccupancyReader.GetOccupiedSlotsAsync(request.CourtId, request.Date, cancellationToken);

        TimeOnly openTime = source.ScheduleForDay.OpenTime;
        TimeOnly closeTime = source.ScheduleForDay.CloseTime;
        var slots = new List<CourtSlotDto>();

        TimeOnly current = openTime;
        while (true)
        {
            TimeOnly next = current.AddMinutes(source.SlotMinutes);
            if (next <= current || next > closeTime)
            {
                break;
            }

            SlotAvailabilityStatus status = ResolveSlotStatus(
                source,
                request.Date,
                current,
                next,
                occupiedSlots);

            decimal price = ResolveSlotPrice(
                source.PricingRulesForDayType,
                source.SlotMinutes,
                current);

            slots.Add(new CourtSlotDto(current, next, status, price));

            if (next == closeTime)
            {
                break;
            }

            current = next;
        }

        return Result.Success(new CourtAvailabilityDto(
            source.CourtId,
            source.CourtName,
            source.VenueName,
            source.SportType,
            source.CourtStatus,
            source.SlotMinutes,
            request.Date,
            IsClosed: false,
            OpenTime: openTime,
            CloseTime: closeTime,
            Slots: slots));
    }

    private static SlotAvailabilityStatus ResolveSlotStatus(
        CourtAvailabilitySource source,
        DateOnly date,
        TimeOnly slotStart,
        TimeOnly slotEnd,
        IReadOnlyDictionary<TimeOnly, SlotAvailabilityStatus> occupiedSlots)
    {
        if (source.CourtStatus == CourtStatus.Maintenance)
        {
            return SlotAvailabilityStatus.Maintenance;
        }

        if (source.MaintenanceBlocks.Count > 0)
        {
            DateTimeOffset slotStartUtc = new DateTimeOffset(date.ToDateTime(slotStart), VietnamOffset).ToUniversalTime();
            DateTimeOffset slotEndUtc = new DateTimeOffset(date.ToDateTime(slotEnd), VietnamOffset).ToUniversalTime();

            if (source.MaintenanceBlocks.Any(b => b.StartAtUtc < slotEndUtc && slotStartUtc < b.EndAtUtc))
            {
                return SlotAvailabilityStatus.Maintenance;
            }
        }

        if (occupiedSlots.TryGetValue(slotStart, out SlotAvailabilityStatus occupiedStatus))
        {
            return occupiedStatus;
        }

        return SlotAvailabilityStatus.Available;
    }

    private static decimal ResolveSlotPrice(
        IReadOnlyList<PricingRuleDto> rules,
        int slotMinutes,
        TimeOnly slotStart)
    {
        PricingRuleDto? matched = rules.FirstOrDefault(r =>
            r.StartTime <= slotStart && slotStart < r.EndTime);

        if (matched is null)
        {
            return 0m;
        }

        decimal ratio = slotMinutes / 60m;
        return decimal.Round(matched.PricePerHour * ratio, 2, MidpointRounding.AwayFromZero);
    }
}
