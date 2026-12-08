using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;

namespace SportHub.Application.Features.Admin.Queries.GetAdminReportSummary;

[Authorize(Roles = "Admin")]
public sealed record GetAdminReportSummaryQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null) : IQuery<Result<AdminReportSummaryDto>>;

public sealed class GetAdminReportSummaryQueryHandler(IBookingQueries bookingQueries)
    : IRequestHandler<GetAdminReportSummaryQuery, Result<AdminReportSummaryDto>>
{
    public async Task<Result<AdminReportSummaryDto>> Handle(
        GetAdminReportSummaryQuery request,
        CancellationToken cancellationToken)
    {
        AdminReportSummaryDto summary = await bookingQueries.GetAdminReportSummaryAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        return Result.Success(summary);
    }
}
