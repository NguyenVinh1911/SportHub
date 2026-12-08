using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Courts.Queries.GetCourts;

public sealed class GetCourtsQueryHandler(ICourtCatalogQueries catalogQueries)
    : IRequestHandler<GetCourtsQuery, Result<PagedResult<CourtSummaryDto>>>
{
    public async Task<Result<PagedResult<CourtSummaryDto>>> Handle(
        GetCourtsQuery request,
        CancellationToken cancellationToken)
    {
        PagedResult<CourtSummaryDto> result = await catalogQueries.GetCourtsAsync(
            request.VenueId,
            request.District,
            request.SportType,
            request.Date,
            request.FromTime,
            request.ToTime,
            request.Search,
            request.Page,
            request.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
