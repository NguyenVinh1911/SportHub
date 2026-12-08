using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Models;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Venues.Queries.GetVenues;

public sealed record GetVenuesQuery(
    string? District = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 12) : IQuery<Result<PagedResult<VenueSummaryDto>>>;
