using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Commands.RequestCancelBooking;

public sealed record CancelRequestResponse(
    Guid BookingId,
    BookingStatus BookingStatus,
    bool ImmediatelyCancelled,
    decimal RefundPercent);

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record RequestCancelBookingCommand(
    Guid BookingId,
    string Reason) : ICommand<Result<CancelRequestResponse>>;

public sealed class RequestCancelBookingCommandValidator : AbstractValidator<RequestCancelBookingCommand>
{
    public RequestCancelBookingCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Vui lòng nhập lý do hủy đơn.")
            .MaximumLength(400);
    }
}

public sealed class RequestCancelBookingCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<RequestCancelBookingCommand, Result<CancelRequestResponse>>
{
    public async Task<Result<CancelRequestResponse>> Handle(
        RequestCancelBookingCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<CancelRequestResponse>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<CancelRequestResponse>(
                Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        bool isStaffOrAdmin = currentUser.IsInRole(nameof(UserRole.Staff)) ||
                              currentUser.IsInRole(nameof(UserRole.Admin));

        if (!isStaffOrAdmin && booking.CustomerId != currentUser.UserId.Value)
        {
            return Result.Failure<CancelRequestResponse>(
                Error.Forbidden("booking.not_owner", "Bạn không có quyền thao tác đơn đặt sân này."));
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        Result<BookingChangeRequest?> result = booking.RequestCancel(
            currentUser.UserId.Value.ToString(),
            utcNow,
            request.Reason);

        if (result.IsFailure)
        {
            return Result.Failure<CancelRequestResponse>(result.Error);
        }

        bool immediatelyCancelled = result.Value is null;
        if (immediatelyCancelled && booking.PromotionId.HasValue)
        {
            Promotion? promo = await bookingRepository.GetPromotionByIdAsync(booking.PromotionId.Value, cancellationToken);
            promo?.ReleaseUsage();
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new CancelRequestResponse(
            booking.Id,
            booking.Status,
            immediatelyCancelled,
            result.Value?.RefundPercent ?? 100m));
    }
}
