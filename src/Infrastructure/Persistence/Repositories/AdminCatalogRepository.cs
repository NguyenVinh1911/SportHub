using Microsoft.EntityFrameworkCore;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Repositories;

public sealed class AdminCatalogRepository(ApplicationDbContext dbContext) : IAdminCatalogRepository
{
    public Task<Venue?> GetVenueByIdAsync(Guid venueId, CancellationToken cancellationToken) =>
        dbContext.Venues.Include(v => v.Courts).FirstOrDefaultAsync(v => v.Id == venueId, cancellationToken);

    public async Task AddVenueAsync(Venue venue, CancellationToken cancellationToken) =>
        await dbContext.Venues.AddAsync(venue, cancellationToken);

    public void RemoveVenue(Venue venue) =>
        dbContext.Venues.Remove(venue);

    public Task<Court?> GetCourtByIdWithDetailsAsync(Guid courtId, CancellationToken cancellationToken) =>
        dbContext.Courts
            .Include(c => c.OperatingSchedules)
            .Include(c => c.PricingRules)
            .FirstOrDefaultAsync(c => c.Id == courtId, cancellationToken);

    public async Task AddCourtAsync(Court court, CancellationToken cancellationToken) =>
        await dbContext.Courts.AddAsync(court, cancellationToken);

    public void RemoveCourt(Court court) =>
        dbContext.Courts.Remove(court);

    public Task<AddOnService?> GetAddOnServiceByIdAsync(Guid serviceId, CancellationToken cancellationToken) =>
        dbContext.AddOnServices.FirstOrDefaultAsync(s => s.Id == serviceId, cancellationToken);

    public async Task<IReadOnlyList<AdminAddOnServiceDto>> GetAllAddOnServicesAsync(CancellationToken cancellationToken) =>
        await dbContext.AddOnServices
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new AdminAddOnServiceDto(s.Id, s.Name, s.Description, s.UnitLabel, s.UnitPrice, s.IsActive))
            .ToListAsync(cancellationToken);

    public async Task AddAddOnServiceAsync(AddOnService service, CancellationToken cancellationToken) =>
        await dbContext.AddOnServices.AddAsync(service, cancellationToken);

    public void RemoveAddOnService(AddOnService service) =>
        dbContext.AddOnServices.Remove(service);

    public Task<Promotion?> GetPromotionByIdAsync(Guid promotionId, CancellationToken cancellationToken) =>
        dbContext.Promotions.FirstOrDefaultAsync(p => p.Id == promotionId, cancellationToken);

    public Task<bool> PromotionCodeExistsAsync(string normalizedCode, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Promotions
            .AsNoTracking()
            .AnyAsync(p => p.Code == normalizedCode && (!excludeId.HasValue || p.Id != excludeId.Value), cancellationToken);

    public async Task<PagedResult<PromotionDto>> GetPromotionsAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Promotions.AsNoTracking();
        int totalCount = await query.CountAsync(cancellationToken);

        List<PromotionDto> items = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PromotionDto(
                p.Id,
                p.Code,
                p.Description,
                p.DiscountType,
                p.DiscountValue,
                p.MinOrderAmount,
                p.ApplicableSportType,
                p.MaxUses,
                p.UsedCount,
                p.StartAtUtc,
                p.EndAtUtc,
                p.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<PromotionDto>(items, totalCount, page, pageSize);
    }

    public async Task AddPromotionAsync(Promotion promotion, CancellationToken cancellationToken) =>
        await dbContext.Promotions.AddAsync(promotion, cancellationToken);

    public void RemovePromotion(Promotion promotion) =>
        dbContext.Promotions.Remove(promotion);
}
