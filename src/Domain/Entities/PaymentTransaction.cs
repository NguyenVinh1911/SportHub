using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Tracks COD or Online payment lifecycle and gateway reconciliation details for a booking.
/// </summary>
public sealed class PaymentTransaction : BaseAuditableEntity
{
    private PaymentTransaction()
    {
    }

    private PaymentTransaction(
        Guid id,
        Guid bookingId,
        PaymentMethod method,
        decimal amount,
        string? gatewayRef,
        string? idempotencyKey) : base(id)
    {
        BookingId = bookingId;
        Method = method;
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Status = PaymentStatus.Pending;
        GatewayRef = gatewayRef;
        IdempotencyKey = idempotencyKey;
    }

    public Guid BookingId { get; private set; }

    public PaymentMethod Method { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string? GatewayRef { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public DateTimeOffset? PaidAtUtc { get; private set; }

    public string? GatewayPayload { get; private set; }

    public static Result<PaymentTransaction> CreatePending(
        Guid bookingId,
        PaymentMethod method,
        decimal amount,
        string? gatewayRef = null,
        string? idempotencyKey = null)
    {
        if (bookingId == Guid.Empty)
        {
            return Result.Failure<PaymentTransaction>(
                Error.Validation("payment.booking.required", "Giao dịch phải gắn với một đơn đặt sân."));
        }

        if (amount < 0m)
        {
            return Result.Failure<PaymentTransaction>(
                Error.Validation("payment.amount.invalid", "Số tiền thanh toán không được âm."));
        }

        return Result.Success(new PaymentTransaction(
            Guid.NewGuid(),
            bookingId,
            method,
            amount,
            gatewayRef,
            string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim()));
    }

    public Result MarkSucceeded(DateTimeOffset paidAtUtc, string? gatewayRef = null, string? payload = null)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            return Result.Success();
        }

        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(
                Error.Conflict("payment.invalid_transition", "Trạng thái giao dịch không thể chuyển sang thành công."));
        }

        Status = PaymentStatus.Succeeded;
        PaidAtUtc = paidAtUtc;
        if (!string.IsNullOrWhiteSpace(gatewayRef))
        {
            GatewayRef = gatewayRef.Trim();
        }
        GatewayPayload = payload;
        return Result.Success();
    }

    public Result MarkFailed(string? payload = null)
    {
        if (Status == PaymentStatus.Failed)
        {
            return Result.Success();
        }

        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(
                Error.Conflict("payment.invalid_transition", "Trạng thái giao dịch không thể chuyển sang thất bại."));
        }

        Status = PaymentStatus.Failed;
        GatewayPayload = payload;
        return Result.Success();
    }

    public Result MarkRefunded(string? payload = null)
    {
        if (Status == PaymentStatus.Refunded)
        {
            return Result.Success();
        }

        if (Status != PaymentStatus.Succeeded)
        {
            return Result.Failure(
                Error.Conflict("payment.invalid_transition", "Chỉ hoàn tiền được giao dịch đã thanh toán thành công."));
        }

        Status = PaymentStatus.Refunded;
        GatewayPayload = payload;
        return Result.Success();
    }
}
