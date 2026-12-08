using Microsoft.EntityFrameworkCore;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Application.Features.Courts.Queries.GetCourts;
using SportHub.Application.Features.Venues.Queries.GetVenues;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence.Queries;

/// <summary>
/// EF Core read-only projection queries for SportHub catalog and availability.
/// </summary>
public sealed class CourtCatalogQueries(ApplicationDbContext dbContext) : ICourtCatalogQueries
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<PagedResult<VenueSummaryDto>> GetVenuesAsync(
        string? district,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Venues
            .AsNoTracking()
            .Where(v => v.IsActive);

        if (!string.IsNullOrWhiteSpace(district))
        {
            string normalizedDistrict = district.Trim().ToLowerInvariant();
            query = query.Where(v => v.District.ToLower() == normalizedDistrict);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(v =>
                v.Name.ToLower().Contains(term) ||
                v.Address.ToLower().Contains(term) ||
                v.District.ToLower().Contains(term));
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<VenueSummaryDto> items = await query
            .OrderBy(v => v.District)
            .ThenBy(v => v.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VenueSummaryDto(
                v.Id,
                v.Name,
                v.Address,
                v.District,
                v.Description,
                v.PhoneNumber,
                v.Courts.Count(c => c.IsActive)))
            .ToListAsync(cancellationToken);

        return new PagedResult<VenueSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<string>> GetDistrictsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Venues
            .AsNoTracking()
            .Where(v => v.IsActive)
            .Select(v => v.District)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<CourtSummaryDto>> GetCourtsAsync(
        Guid? venueId,
        string? district,
        SportType? sportType,
        DateOnly? date,
        TimeOnly? fromTime,
        TimeOnly? toTime,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query =
            from c in dbContext.Courts.AsNoTracking()
            join v in dbContext.Venues.AsNoTracking() on c.VenueId equals v.Id
            where v.IsActive && c.IsActive
            select new { Court = c, Venue = v };

        if (venueId.HasValue)
        {
            query = query.Where(x => x.Court.VenueId == venueId.Value);
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            string normalizedDistrict = district.Trim().ToLowerInvariant();
            query = query.Where(x => x.Venue.District.ToLower() == normalizedDistrict);
        }

        if (sportType.HasValue)
        {
            query = query.Where(x => x.Court.SportType == sportType.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Court.Name.ToLower().Contains(term) ||
                x.Venue.Name.ToLower().Contains(term) ||
                x.Venue.Address.ToLower().Contains(term) ||
                x.Venue.District.ToLower().Contains(term));
        }

        if (date.HasValue)
        {
            DayOfWeek dayOfWeek = date.Value.DayOfWeek;
            query = query.Where(x =>
                x.Court.Status == CourtStatus.Available &&
                x.Court.OperatingSchedules.Any(s =>
                    s.DayOfWeek == dayOfWeek &&
                    !s.IsClosed &&
                    (!fromTime.HasValue || s.OpenTime <= fromTime.Value) &&
                    (!toTime.HasValue || s.CloseTime >= toTime.Value)));
        }
        else if (fromTime.HasValue || toTime.HasValue)
        {
            query = query.Where(x =>
                x.Court.OperatingSchedules.Any(s =>
                    !s.IsClosed &&
                    (!fromTime.HasValue || s.OpenTime <= fromTime.Value) &&
                    (!toTime.HasValue || s.CloseTime >= toTime.Value)));
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<CourtSummaryDto> items = await query
            .OrderBy(x => x.Venue.Name)
            .ThenBy(x => x.Court.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CourtSummaryDto(
                x.Court.Id,
                x.Venue.Id,
                x.Venue.Name,
                x.Venue.Address,
                x.Venue.District,
                x.Court.Name,
                x.Court.SportType,
                x.Court.Status,
                x.Court.SlotMinutes,
                x.Court.Description,
                x.Court.PricingRules.Min(r => (decimal?)r.PricePerHour) ?? 0m,
                x.Court.PricingRules.Max(r => (decimal?)r.PricePerHour) ?? 0m))
            .ToListAsync(cancellationToken);

        return new PagedResult<CourtSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<CourtDetailDto?> GetCourtByIdAsync(Guid courtId, CancellationToken cancellationToken)
    {
        return await (
            from c in dbContext.Courts.AsNoTracking()
            join v in dbContext.Venues.AsNoTracking() on c.VenueId equals v.Id
            where c.Id == courtId && v.IsActive && c.IsActive
            select new CourtDetailDto(
                c.Id,
                v.Id,
                v.Name,
                v.Address,
                v.District,
                v.PhoneNumber,
                c.Name,
                c.SportType,
                c.Status,
                c.SlotMinutes,
                c.Description,
                c.OperatingSchedules
                    .OrderBy(s => s.DayOfWeek)
                    .Select(s => new OperatingScheduleDto(s.DayOfWeek, s.OpenTime, s.CloseTime, s.IsClosed))
                    .ToList(),
                c.PricingRules
                    .OrderBy(r => r.DayType)
                    .ThenBy(r => r.StartTime)
                    .Select(r => new PricingRuleDto(r.DayType, r.StartTime, r.EndTime, r.PricePerHour))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CourtAvailabilitySource?> GetCourtAvailabilitySourceAsync(
        Guid courtId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        DayOfWeek dayOfWeek = date.DayOfWeek;
        DayType dayType = dayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            ? DayType.Weekend
            : DayType.Weekday;

        DateTimeOffset dayStartUtc = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), VietnamOffset).ToUniversalTime();
        DateTimeOffset dayEndUtc = dayStartUtc.AddDays(1);

        var data = await (
            from c in dbContext.Courts.AsNoTracking()
            join v in dbContext.Venues.AsNoTracking() on c.VenueId equals v.Id
            where c.Id == courtId && v.IsActive && c.IsActive
            select new
            {
                c.Id,
                CourtName = c.Name,
                VenueName = v.Name,
                c.SportType,
                c.Status,
                c.SlotMinutes,
                Schedule = c.OperatingSchedules
                    .Where(s => s.DayOfWeek == dayOfWeek)
                    .Select(s => new OperatingScheduleDto(s.DayOfWeek, s.OpenTime, s.CloseTime, s.IsClosed))
                    .FirstOrDefault(),
                Rules = c.PricingRules
                    .Where(r => r.DayType == dayType)
                    .OrderBy(r => r.StartTime)
                    .Select(r => new PricingRuleDto(r.DayType, r.StartTime, r.EndTime, r.PricePerHour))
                    .ToList(),
                MaintenanceBlocks = c.MaintenanceBlocks
                    .Where(m => m.IsActive && m.StartAtUtc < dayEndUtc && m.EndAtUtc > dayStartUtc)
                    .Select(m => new MaintenanceWindowDto(m.StartAtUtc, m.EndAtUtc, m.Reason))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (data is null)
        {
            return null;
        }

        return new CourtAvailabilitySource(
            data.Id,
            data.CourtName,
            data.VenueName,
            data.SportType,
            data.Status,
            data.SlotMinutes,
            data.Schedule,
            data.Rules,
            data.MaintenanceBlocks);
    }

    public async Task<IReadOnlyList<AddOnServiceDto>> GetActiveAddOnServicesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.AddOnServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new AddOnServiceDto(
                s.Id,
                s.Name,
                s.Description,
                s.UnitLabel,
                s.UnitPrice))
            .ToListAsync(cancellationToken);
    }
}
