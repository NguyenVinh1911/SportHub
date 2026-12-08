using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Models;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Courts.Queries.GetCourts;

public sealed record GetCourtsQuery(
    Guid? VenueId = null,
    string? District = null,
    SportType? SportType = null,
    DateOnly? Date = null,
    TimeOnly? FromTime = null,
    TimeOnly? ToTime = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 12) : IQuery<Result<PagedResult<CourtSummaryDto>>>;
