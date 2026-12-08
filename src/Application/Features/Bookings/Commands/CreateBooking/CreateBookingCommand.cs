using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Commands.CreateBooking;

[Authorize(Roles = "Customer,Staff,Admin")]
public sealed record CreateBookingCommand(
    Guid CourtId,
    DateOnly SlotDate,
    TimeOnly StartTime,
    int DurationMinutes,
    PaymentMethod PaymentMethod = PaymentMethod.Cod,
    string? PromotionCode = null,
    string? Note = null,
    IReadOnlyList<BookingServiceInput>? Services = null,
    string? IdempotencyKey = null) : ICommand<Result<CreateBookingResponse>>;
