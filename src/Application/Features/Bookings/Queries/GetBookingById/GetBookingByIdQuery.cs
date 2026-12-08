using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Queries.GetBookingById;

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record GetBookingByIdQuery(Guid BookingId) : IQuery<Result<BookingDetailDto>>;

public sealed class GetBookingByIdQueryValidator : AbstractValidator<GetBookingByIdQuery>
{
    public GetBookingByIdQueryValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
    }
}

public sealed class GetBookingByIdQueryHandler(
    IBookingQueries bookingQueries,
    ICurrentUser currentUser)
    : IRequestHandler<GetBookingByIdQuery, Result<BookingDetailDto>>
{
    public async Task<Result<BookingDetailDto>> Handle(
        GetBookingByIdQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<BookingDetailDto>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        BookingDetailDto? detail = await bookingQueries.GetBookingDetailAsync(request.BookingId, cancellationToken);
        if (detail is null)
        {
            return Result.Failure<BookingDetailDto>(
                Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        bool isStaffOrAdmin = currentUser.IsInRole(nameof(UserRole.Staff)) ||
                              currentUser.IsInRole(nameof(UserRole.Admin));

        if (!isStaffOrAdmin && detail.CustomerId != currentUser.UserId.Value)
        {
            return Result.Failure<BookingDetailDto>(
                Error.Forbidden("booking.not_owner", "Bạn không có quyền xem đơn đặt sân này."));
        }

        return Result.Success(detail);
    }
}
