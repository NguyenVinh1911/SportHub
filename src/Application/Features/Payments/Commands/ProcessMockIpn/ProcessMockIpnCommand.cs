using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Payments.Commands.ProcessMockIpn;

public sealed record ProcessMockIpnCommand(
    string GatewayRef,
    decimal Amount,
    string Status,
    string Signature,
    string? RawPayload = null) : ICommand<Result<ProcessIpnResponse>>;

public sealed class ProcessMockIpnCommandValidator : AbstractValidator<ProcessMockIpnCommand>
{
    public ProcessMockIpnCommandValidator()
    {
        RuleFor(x => x.GatewayRef).NotEmpty();
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Status)
            .Must(s => s is "SUCCEEDED" or "FAILED")
            .WithMessage("Trạng thái IPN chỉ nhận SUCCEEDED hoặc FAILED.");
        RuleFor(x => x.Signature).NotEmpty();
    }
}

public sealed class ProcessMockIpnCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    IPaymentGateway paymentGateway,
    TimeProvider timeProvider)
    : IRequestHandler<ProcessMockIpnCommand, Result<ProcessIpnResponse>>
{
    public async Task<Result<ProcessIpnResponse>> Handle(
        ProcessMockIpnCommand request,
        CancellationToken cancellationToken)
    {
        if (!paymentGateway.VerifyMockSignature(request.GatewayRef, request.Amount, request.Status, request.Signature))
        {
            return Result.Failure<ProcessIpnResponse>(
                Error.Validation("payment.invalid_signature", "Chữ ký IPN không hợp lệ."));
        }

        PaymentTransaction? tx = await bookingRepository.GetPaymentByGatewayRefAsync(request.GatewayRef, cancellationToken);
        if (tx is null)
        {
            return Result.Failure<ProcessIpnResponse>(
                Error.NotFound("payment.not_found", "Không tìm thấy giao dịch thanh toán."));
        }

        Booking? booking = await bookingRepository.GetBookingByIdWithDetailsAsync(tx.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<ProcessIpnResponse>(
                Error.NotFound("booking.not_found", "Không tìm thấy đơn đặt sân."));
        }

        if (tx.Amount != decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero))
        {
            return Result.Failure<ProcessIpnResponse>(
                Error.Validation("payment.amount_mismatch", "Số tiền IPN không khớp với đơn đặt sân."));
        }

        if (tx.Status != PaymentStatus.Pending)
        {
            return Result.Success(new ProcessIpnResponse(
                booking.Id,
                booking.BookingCode,
                booking.Status,
                tx.Status));
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        if (request.Status == "SUCCEEDED")
        {
            if (booking.Status == BookingStatus.PendingPayment)
            {
                Result txResult = tx.MarkSucceeded(utcNow, request.GatewayRef, request.RawPayload);
                if (txResult.IsFailure)
                {
                    return Result.Failure<ProcessIpnResponse>(txResult.Error);
                }

                Result confirmResult = booking.Confirm("mock-gateway", utcNow, "Thanh toán online thành công qua Mock Gateway");
                if (confirmResult.IsFailure)
                {
                    return Result.Failure<ProcessIpnResponse>(confirmResult.Error);
                }
            }
            else
            {
                tx.MarkFailed("Đơn đã hết hạn trước khi nhận IPN.");
            }
        }
        else
        {
            tx.MarkFailed(request.RawPayload ?? "Thanh toán bị hủy hoặc thất bại tại cổng.");
            if (booking.Status == BookingStatus.PendingPayment)
            {
                booking.MarkExpired(utcNow, "Thanh toán online thất bại — giải phóng slot");
                if (booking.PromotionId.HasValue)
                {
                    Promotion? promo = await bookingRepository.GetPromotionByIdAsync(booking.PromotionId.Value, cancellationToken);
                    promo?.ReleaseUsage();
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new ProcessIpnResponse(
            booking.Id,
            booking.BookingCode,
            booking.Status,
            tx.Status));
    }
}
