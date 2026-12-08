using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Courts.Queries.GetCourtAvailability;

public sealed record GetCourtAvailabilityQuery(
    Guid CourtId,
    DateOnly Date) : IQuery<Result<CourtAvailabilityDto>>;
