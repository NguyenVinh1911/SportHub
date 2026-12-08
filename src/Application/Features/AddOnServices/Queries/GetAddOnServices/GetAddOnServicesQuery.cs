using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;

public sealed record GetAddOnServicesQuery : IQuery<Result<IReadOnlyList<AddOnServiceDto>>>;

public sealed class GetAddOnServicesQueryHandler(ICourtCatalogQueries catalogQueries)
    : IRequestHandler<GetAddOnServicesQuery, Result<IReadOnlyList<AddOnServiceDto>>>
{
    public async Task<Result<IReadOnlyList<AddOnServiceDto>>> Handle(
        GetAddOnServicesQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<AddOnServiceDto> services =
            await catalogQueries.GetActiveAddOnServicesAsync(cancellationToken);

        return Result.Success(services);
    }
}
