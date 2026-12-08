using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Courts.Queries.GetCourtById;

public sealed class GetCourtByIdQueryHandler(ICourtCatalogQueries catalogQueries)
    : IRequestHandler<GetCourtByIdQuery, Result<CourtDetailDto>>
{
    public async Task<Result<CourtDetailDto>> Handle(
        GetCourtByIdQuery request,
        CancellationToken cancellationToken)
    {
        CourtDetailDto? court = await catalogQueries.GetCourtByIdAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure<CourtDetailDto>(
                Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        return Result.Success(court);
    }
}
