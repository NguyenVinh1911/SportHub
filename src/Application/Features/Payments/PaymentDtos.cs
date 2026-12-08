using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Payments;

public sealed record InitOnlinePaymentResponse(
    Guid BookingId,
    string BookingCode,
    string GatewayRef,
    decimal Amount,
    string PaymentUrl);

public sealed record ProcessIpnResponse(
    Guid BookingId,
    string BookingCode,
    BookingStatus BookingStatus,
    PaymentStatus PaymentStatus);
