using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Venues.Queries.GetDistricts;

public sealed record GetDistrictsQuery : IQuery<Result<IReadOnlyList<string>>>;

public sealed class GetDistrictsQueryHandler(ICourtCatalogQueries catalogQueries)
    : IRequestHandler<GetDistrictsQuery, Result<IReadOnlyList<string>>>
{
    public async Task<Result<IReadOnlyList<string>>> Handle(
        GetDistrictsQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> districts = await catalogQueries.GetDistrictsAsync(cancellationToken);
        return Result.Success(districts);
    }
}
