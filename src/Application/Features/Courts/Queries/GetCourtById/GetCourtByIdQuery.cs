using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Courts.Queries.GetCourtById;

public sealed record GetCourtByIdQuery(Guid CourtId) : IQuery<Result<CourtDetailDto>>;
