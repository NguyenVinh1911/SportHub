using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Staff.Commands.BookingLifecycle;

[Authorize(Roles = "Staff,Admin")]
public sealed record ConfirmBookingCommand(Guid BookingId, string? Note = null) : ICommand<Result>;

[Authorize(Roles = "Staff,Admin")]
public sealed record RejectBookingCommand(Guid BookingId, string Reason) : ICommand<Result>;

[Authorize(Roles = "Staff,Admin")]
public sealed record CheckInBookingCommand(Guid BookingId) : ICommand<Result>;

[Authorize(Roles = "Staff,Admin")]
public sealed record CompleteBookingCommand(Guid BookingId) : ICommand<Result>;

[Authorize(Roles = "Staff,Admin")]
public sealed record MarkNoShowBookingCommand(Guid BookingId, string? Note = null) : ICommand<Result>;

public sealed class RejectBookingCommandValidator : AbstractValidator<RejectBookingCommand>
{
    public RejectBookingCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Vui lòng nhập lý do từ chối.");
    }
}

public sealed class BookingLifecycleCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmBookingCommand, Result>,
      IRequestHandler<RejectBookingCommand, Result>,
      IRequestHandler<CheckInBookingCommand, Result>,
      IRequestHandler<CompleteBookingCommand, Result>,
      IRequestHandler<MarkNoShowBookingCommand, Result>
{
    public async Task<Result> Handle(ConfirmBookingCommand request, CancellationToken cancellationToken)
    {
        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        string actorId = currentUser.UserId?.ToString() ?? "staff";
        Result result = booking.Confirm(actorId, timeProvider.GetUtcNow(), request.Note);
        if (result.IsFailure)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(RejectBookingCommand request, CancellationToken cancellationToken)
    {
        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        string actorId = currentUser.UserId?.ToString() ?? "staff";
        Result result = booking.Reject(actorId, timeProvider.GetUtcNow(), request.Reason);
        if (result.IsFailure)
        {
            return result;
        }

        if (booking.PromotionId.HasValue)
        {
            Promotion? promo = await bookingRepository.GetPromotionByIdAsync(booking.PromotionId.Value, cancellationToken);
            promo?.ReleaseUsage();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(CheckInBookingCommand request, CancellationToken cancellationToken)
    {
        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        string actorId = currentUser.UserId?.ToString() ?? "staff";
        Result result = booking.CheckIn(actorId, timeProvider.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(CompleteBookingCommand request, CancellationToken cancellationToken)
    {
        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        string actorId = currentUser.UserId?.ToString() ?? "staff";
        Result result = booking.Complete(actorId, utcNow);
        if (result.IsFailure)
        {
            return result;
        }

        if (booking.PaymentMethod == PaymentMethod.Cod)
        {
            PaymentTransaction? tx = await bookingRepository.GetLatestPaymentByBookingIdAsync(booking.Id, cancellationToken);
            if (tx is not null && tx.Status == PaymentStatus.Pending)
            {
                tx.MarkSucceeded(utcNow, $"COD-{booking.BookingCode}", "Thu tiền COD tại sân");
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(MarkNoShowBookingCommand request, CancellationToken cancellationToken)
    {
        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure(Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        string actorId = currentUser.UserId?.ToString() ?? "staff";
        Result result = booking.MarkNoShow(actorId, timeProvider.GetUtcNow(), request.Note);
        if (result.IsFailure)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
