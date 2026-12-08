using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Venues.Queries.GetVenues;

public sealed class GetVenuesQueryHandler(ICourtCatalogQueries catalogQueries)
    : IRequestHandler<GetVenuesQuery, Result<PagedResult<VenueSummaryDto>>>
{
    public async Task<Result<PagedResult<VenueSummaryDto>>> Handle(
        GetVenuesQuery request,
        CancellationToken cancellationToken)
    {
        PagedResult<VenueSummaryDto> result = await catalogQueries.GetVenuesAsync(
            request.District,
            request.Search,
            request.Page,
            request.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
