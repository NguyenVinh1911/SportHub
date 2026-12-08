using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Payments.Commands.InitOnlinePayment;

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record InitOnlinePaymentCommand(Guid BookingId) : ICommand<Result<InitOnlinePaymentResponse>>;

public sealed class InitOnlinePaymentCommandValidator : AbstractValidator<InitOnlinePaymentCommand>
{
    public InitOnlinePaymentCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
    }
}

public sealed class InitOnlinePaymentCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    IPaymentGateway paymentGateway,
    TimeProvider timeProvider)
    : IRequestHandler<InitOnlinePaymentCommand, Result<InitOnlinePaymentResponse>>
{
    public async Task<Result<InitOnlinePaymentResponse>> Handle(
        InitOnlinePaymentCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<InitOnlinePaymentResponse>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập."));
        }

        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<InitOnlinePaymentResponse>(
                Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        if (booking.CustomerId != currentUser.UserId.Value &&
            !currentUser.IsInRole(nameof(UserRole.Staff)) &&
            !currentUser.IsInRole(nameof(UserRole.Admin)))
        {
            return Result.Failure<InitOnlinePaymentResponse>(
                Error.Forbidden("booking.not_owner", "Bạn không có quyền thanh toán đơn này."));
        }

        if (booking.PaymentMethod != PaymentMethod.Online || booking.Status != BookingStatus.PendingPayment)
        {
            return Result.Failure<InitOnlinePaymentResponse>(
                Error.Conflict("payment.booking_not_pending", "Đơn đặt sân không ở trạng thái chờ thanh toán online."));
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        if (booking.PaymentExpiresAtUtc.HasValue && booking.PaymentExpiresAtUtc.Value <= utcNow)
        {
            booking.MarkExpired(utcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Failure<InitOnlinePaymentResponse>(
                Error.Conflict("payment.expired", "Phiên giữ chỗ 15 phút đã hết hạn."));
        }

        PaymentTransaction? tx = await bookingRepository.GetLatestPaymentByBookingIdAsync(booking.Id, cancellationToken);
        if (tx is null || string.IsNullOrWhiteSpace(tx.GatewayRef))
        {
            string gatewayRef = $"MOCK-{booking.Id.ToString("N")[..12].ToUpperInvariant()}";
            tx = PaymentTransaction.CreatePending(booking.Id, PaymentMethod.Online, booking.TotalAmount, gatewayRef).Value;
            await bookingRepository.AddPaymentTransactionAsync(tx, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        string paymentUrl = paymentGateway.CreateMockPaymentUrl(
            booking.Id,
            booking.BookingCode,
            booking.TotalAmount,
            tx.GatewayRef!);

        return Result.Success(new InitOnlinePaymentResponse(
            booking.Id,
            booking.BookingCode,
            tx.GatewayRef!,
            booking.TotalAmount,
            paymentUrl));
    }
}
