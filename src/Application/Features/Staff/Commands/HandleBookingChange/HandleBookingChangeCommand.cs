using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Staff.Commands.HandleBookingChange;

[Authorize(Roles = "Staff,Admin")]
public sealed record HandleBookingChangeCommand(
    Guid BookingId,
    Guid ChangeRequestId,
    bool Approve,
    bool IsExceptionRefund100 = false,
    string? StaffNote = null) : ICommand<Result>;

public sealed class HandleBookingChangeCommandValidator : AbstractValidator<HandleBookingChangeCommand>
{
    public HandleBookingChangeCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.ChangeRequestId).NotEmpty();
    }
}

public sealed class HandleBookingChangeCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<HandleBookingChangeCommand, Result>
{
    public async Task<Result> Handle(
        HandleBookingChangeCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure(Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        BookingChangeRequest? changeRequest = booking.ChangeRequests.FirstOrDefault(r => r.Id == request.ChangeRequestId);
        if (changeRequest is null)
        {
            return Result.Failure(Error.NotFound("booking.change_request.not_found", "Không tìm thấy yêu cầu hủy/đổi lịch."));
        }

        Guid staffId = currentUser.UserId.Value;
        DateTimeOffset utcNow = timeProvider.GetUtcNow();

        if (!request.Approve)
        {
            Result rejectResult = booking.RejectChangeRequest(request.ChangeRequestId, staffId, utcNow, request.StaffNote);
            if (rejectResult.IsFailure)
            {
                return rejectResult;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        if (changeRequest.Type == BookingChangeType.Cancel)
        {
            Result<decimal> approveCancel = booking.ApproveCancelRequest(
                request.ChangeRequestId,
                staffId,
                utcNow,
                request.IsExceptionRefund100,
                request.StaffNote);

            if (approveCancel.IsFailure)
            {
                return approveCancel;
            }

            if (approveCancel.Value > 0m)
            {
                PaymentTransaction? tx = await bookingRepository.GetLatestPaymentByBookingIdAsync(booking.Id, cancellationToken);
                if (tx is not null && tx.Status == PaymentStatus.Succeeded)
                {
                    tx.MarkRefunded($"Hoàn {approveCancel.Value:0}% theo chính sách hủy đơn");
                }
            }

            if (booking.PromotionId.HasValue)
            {
                Promotion? promo = await bookingRepository.GetPromotionByIdAsync(booking.PromotionId.Value, cancellationToken);
                promo?.ReleaseUsage();
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        if (!changeRequest.TargetDate.HasValue || !changeRequest.TargetStartTime.HasValue || !changeRequest.TargetEndTime.HasValue)
        {
            return Result.Failure(Error.Validation("booking.reschedule.invalid", "Thông tin khung giờ đổi mới không hợp lệ."));
        }

        Court? court = await bookingRepository.GetCourtForBookingAsync(booking.CourtId, cancellationToken);
        if (court is null || !court.IsActive)
        {
            return Result.Failure(Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        DateOnly newDate = changeRequest.TargetDate.Value;
        TimeOnly newStart = changeRequest.TargetStartTime.Value;
        TimeOnly newEnd = changeRequest.TargetEndTime.Value;

        var newSlotItems = new List<(TimeOnly StartTime, decimal UnitPrice)>();
        for (TimeOnly t = newStart; t < newEnd; t = t.AddMinutes(court.SlotMinutes))
        {
            newSlotItems.Add((t, court.CalculateSlotPrice(newDate, t)));
        }

        bool conflict = await bookingRepository.HasActiveSlotConflictAsync(
            court.Id,
            newDate,
            newSlotItems.Select(x => x.StartTime).ToArray(),
            excludeBookingId: booking.Id,
            cancellationToken);

        if (conflict)
        {
            return Result.Failure(Error.Conflict("slot.already_booked", "Khung giờ muốn đổi sang vừa có người đặt."));
        }

        Result approveReschedule = booking.ApproveRescheduleRequest(
            request.ChangeRequestId,
            staffId,
            utcNow,
            newDate,
            newStart,
            newEnd,
            newSlotItems,
            request.StaffNote);

        if (approveReschedule.IsFailure)
        {
            return approveReschedule;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (bookingRepository.IsUniqueSlotConstraintViolation(ex))
        {
            return Result.Failure(Error.Conflict("slot.already_booked", "Khung giờ đổi mới bị trùng lịch."));
        }

        return Result.Success();
    }
}
