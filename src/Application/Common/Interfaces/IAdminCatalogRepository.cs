using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Domain.Entities;

namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Repository operations for Admin catalog, pricing, add-on services, and promotions management.
/// </summary>
public interface IAdminCatalogRepository
{
    Task<Venue?> GetVenueByIdAsync(Guid venueId, CancellationToken cancellationToken);

    Task AddVenueAsync(Venue venue, CancellationToken cancellationToken);

    void RemoveVenue(Venue venue);

    Task<Court?> GetCourtByIdWithDetailsAsync(Guid courtId, CancellationToken cancellationToken);

    Task AddCourtAsync(Court court, CancellationToken cancellationToken);

    void RemoveCourt(Court court);

    Task<AddOnService?> GetAddOnServiceByIdAsync(Guid serviceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminAddOnServiceDto>> GetAllAddOnServicesAsync(CancellationToken cancellationToken);

    Task AddAddOnServiceAsync(AddOnService service, CancellationToken cancellationToken);

    void RemoveAddOnService(AddOnService service);

    Task<Promotion?> GetPromotionByIdAsync(Guid promotionId, CancellationToken cancellationToken);

    Task<bool> PromotionCodeExistsAsync(string normalizedCode, Guid? excludeId, CancellationToken cancellationToken);

    Task<PagedResult<PromotionDto>> GetPromotionsAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task AddPromotionAsync(Promotion promotion, CancellationToken cancellationToken);

    void RemovePromotion(Promotion promotion);
}
