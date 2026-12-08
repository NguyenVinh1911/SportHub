using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Commands.RequestRescheduleBooking;

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record RequestRescheduleBookingCommand(
    Guid BookingId,
    DateOnly TargetDate,
    TimeOnly TargetStartTime,
    TimeOnly TargetEndTime,
    string Reason) : ICommand<Result<BookingChangeRequestDto>>;

public sealed class RequestRescheduleBookingCommandValidator : AbstractValidator<RequestRescheduleBookingCommand>
{
    public RequestRescheduleBookingCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.TargetDate).NotEqual(default(DateOnly));
        RuleFor(x => x.TargetStartTime).LessThan(x => x.TargetEndTime);
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Vui lòng nhập lý do đổi lịch.")
            .MaximumLength(400);
    }
}

public sealed class RequestRescheduleBookingCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<RequestRescheduleBookingCommand, Result<BookingChangeRequestDto>>
{
    public async Task<Result<BookingChangeRequestDto>> Handle(
        RequestRescheduleBookingCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        if (booking.CustomerId != currentUser.UserId.Value &&
            !currentUser.IsInRole(nameof(UserRole.Staff)) &&
            !currentUser.IsInRole(nameof(UserRole.Admin)))
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.Forbidden("booking.not_owner", "Bạn không có quyền thao tác đơn đặt sân này."));
        }

        Court? court = await bookingRepository.GetCourtForBookingAsync(booking.CourtId, cancellationToken);
        if (court is null || !court.IsActive)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.NotFound("court.not_found", "Sân không còn hoạt động."));
        }

        OperatingSchedule? schedule = court.OperatingSchedules
            .FirstOrDefault(s => s.DayOfWeek == request.TargetDate.DayOfWeek);

        if (schedule is null || schedule.IsClosed ||
            request.TargetStartTime < schedule.OpenTime ||
            request.TargetEndTime > schedule.CloseTime)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.Validation("booking.outside_operating_hours", "Khung giờ đổi mới nằm ngoài giờ hoạt động của sân."));
        }

        int duration = (int)(request.TargetEndTime - request.TargetStartTime).TotalMinutes;
        if (duration % court.SlotMinutes != 0)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.Validation("booking.duration.slot_mismatch", $"Sân này đặt theo bước {court.SlotMinutes} phút."));
        }

        var targetSlotStarts = new List<TimeOnly>();
        for (TimeOnly t = request.TargetStartTime; t < request.TargetEndTime; t = t.AddMinutes(court.SlotMinutes))
        {
            targetSlotStarts.Add(t);
        }

        bool conflict = await bookingRepository.HasActiveSlotConflictAsync(
            court.Id,
            request.TargetDate,
            targetSlotStarts,
            excludeBookingId: booking.Id,
            cancellationToken);

        if (conflict)
        {
            return Result.Failure<BookingChangeRequestDto>(
                Error.Conflict("slot.already_booked", "Khung giờ muốn đổi sang đã có người đặt."));
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        Result<BookingChangeRequest> changeResult = booking.RequestReschedule(
            request.TargetDate,
            request.TargetStartTime,
            request.TargetEndTime,
            request.Reason,
            utcNow);

        if (changeResult.IsFailure)
        {
            return Result.Failure<BookingChangeRequestDto>(changeResult.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        BookingChangeRequest cr = changeResult.Value;
        return Result.Success(new BookingChangeRequestDto(
            cr.Id,
            cr.Type,
            cr.TargetDate,
            cr.TargetStartTime,
            cr.TargetEndTime,
            cr.Reason,
            cr.RefundPercent,
            cr.Status,
            cr.StaffNote,
            cr.CreatedAtUtc,
            cr.HandledAtUtc));
    }
}
