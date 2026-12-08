using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Models;
using SportHub.Application.Common.Security;
using SportHub.Application.Features.Bookings;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Staff.Queries.GetStaffBookings;

[Authorize(Roles = "Staff,Admin")]
public sealed record GetStaffBookingsQuery(
    BookingStatus? Status = null,
    DateOnly? Date = null,
    Guid? CourtId = null,
    string? Search = null,
    bool OnlyPendingChanges = false,
    int Page = 1,
    int PageSize = 20) : IQuery<Result<PagedResult<StaffBookingSummaryDto>>>;

public sealed class GetStaffBookingsQueryValidator : AbstractValidator<GetStaffBookingsQuery>
{
    public GetStaffBookingsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}

public sealed class GetStaffBookingsQueryHandler(IBookingQueries bookingQueries)
    : IRequestHandler<GetStaffBookingsQuery, Result<PagedResult<StaffBookingSummaryDto>>>
{
    public async Task<Result<PagedResult<StaffBookingSummaryDto>>> Handle(
        GetStaffBookingsQuery request,
        CancellationToken cancellationToken)
    {
        PagedResult<StaffBookingSummaryDto> result = await bookingQueries.GetStaffBookingsAsync(
            request.Status,
            request.Date,
            request.CourtId,
            request.Search,
            request.OnlyPendingChanges,
            request.Page,
            request.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
