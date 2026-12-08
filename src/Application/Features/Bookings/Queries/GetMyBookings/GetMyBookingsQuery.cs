using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Models;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Queries.GetMyBookings;

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record GetMyBookingsQuery(
    BookingStatus? Status = null,
    int Page = 1,
    int PageSize = 10) : IQuery<Result<PagedResult<BookingSummaryDto>>>;

public sealed class GetMyBookingsQueryValidator : AbstractValidator<GetMyBookingsQuery>
{
    public GetMyBookingsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}

public sealed class GetMyBookingsQueryHandler(
    IBookingQueries bookingQueries,
    ICurrentUser currentUser)
    : IRequestHandler<GetMyBookingsQuery, Result<PagedResult<BookingSummaryDto>>>
{
    public async Task<Result<PagedResult<BookingSummaryDto>>> Handle(
        GetMyBookingsQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<PagedResult<BookingSummaryDto>>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        PagedResult<BookingSummaryDto> result = await bookingQueries.GetMyBookingsAsync(
            currentUser.UserId.Value,
            request.Status,
            request.Page,
            request.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
