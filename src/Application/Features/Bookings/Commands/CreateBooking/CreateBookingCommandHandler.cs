using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    IPaymentGateway paymentGateway,
    TimeProvider timeProvider)
    : IRequestHandler<CreateBookingCommand, Result<CreateBookingResponse>>
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<Result<CreateBookingResponse>> Handle(
        CreateBookingCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Unauthorized("auth.unauthorized", "Bạn cần đăng nhập để đặt sân."));
        }

        Guid customerId = currentUser.UserId.Value;

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            Booking? existing = await bookingRepository.FindByIdempotencyKeyAsync(
                customerId,
                request.IdempotencyKey.Trim(),
                cancellationToken);

            if (existing is not null)
            {
                PaymentTransaction? existingTx = await bookingRepository.GetLatestPaymentByBookingIdAsync(
                    existing.Id,
                    cancellationToken);

                string? existingUrl = existing.PaymentMethod == PaymentMethod.Online && existingTx?.GatewayRef is not null
                    ? paymentGateway.CreateMockPaymentUrl(
                        existing.Id,
                        existing.BookingCode,
                        existing.TotalAmount,
                        existingTx.GatewayRef)
                    : null;

                return Result.Success(new CreateBookingResponse(
                    existing.Id,
                    existing.BookingCode,
                    existing.Status,
                    existing.PaymentMethod,
                    existing.CourtAmount,
                    existing.ServicesAmount,
                    existing.DiscountAmount,
                    existing.TotalAmount,
                    existing.PaymentExpiresAtUtc,
                    existingUrl));
            }
        }

        Court? court = await bookingRepository.GetCourtForBookingAsync(request.CourtId, cancellationToken);
        if (court is null || !court.IsActive)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.NotFound("court.not_found", "Không tìm thấy sân thể thao đang hoạt động."));
        }

        if (court.Status == CourtStatus.Maintenance)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Conflict("court.maintenance", "Sân hiện đang tạm khóa bảo trì."));
        }

        if (request.DurationMinutes % court.SlotMinutes != 0)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Validation(
                    "booking.duration.slot_mismatch",
                    $"Sân này đặt theo bước {court.SlotMinutes} phút."));
        }

        TimeOnly endTime = request.StartTime.AddMinutes(request.DurationMinutes);
        if (endTime <= request.StartTime)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Validation("booking.time.overflow", "Khung giờ đặt phải nằm trong cùng một ngày."));
        }

        OperatingSchedule? schedule = court.OperatingSchedules
            .FirstOrDefault(s => s.DayOfWeek == request.SlotDate.DayOfWeek);

        if (schedule is null || schedule.IsClosed)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Validation("court.closed_on_date", "Sân không hoạt động vào ngày đã chọn."));
        }

        if (request.StartTime < schedule.OpenTime || endTime > schedule.CloseTime)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Validation(
                    "booking.outside_operating_hours",
                    $"Khung giờ đặt phải nằm trong giờ mở cửa ({schedule.OpenTime:HH:mm}–{schedule.CloseTime:HH:mm})."));
        }

        DateTimeOffset windowStartUtc = new DateTimeOffset(
            request.SlotDate.ToDateTime(request.StartTime),
            VietnamOffset).ToUniversalTime();
        DateTimeOffset windowEndUtc = new DateTimeOffset(
            request.SlotDate.ToDateTime(endTime),
            VietnamOffset).ToUniversalTime();

        bool hasMaintenanceOverlap = court.MaintenanceBlocks.Any(b =>
            b.IsActive && b.StartAtUtc < windowEndUtc && windowStartUtc < b.EndAtUtc);

        if (hasMaintenanceOverlap)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Conflict("slot.maintenance", "Khung giờ đã chọn trùng lịch bảo trì sân."));
        }

        var slotItems = new List<(TimeOnly StartTime, decimal UnitPrice)>();
        for (TimeOnly current = request.StartTime; current < endTime; current = current.AddMinutes(court.SlotMinutes))
        {
            decimal unitPrice = court.CalculateSlotPrice(request.SlotDate, current);
            slotItems.Add((current, unitPrice));
        }

        TimeOnly[] slotStarts = slotItems.Select(x => x.StartTime).ToArray();
        bool hasConflict = await bookingRepository.HasActiveSlotConflictAsync(
            court.Id,
            request.SlotDate,
            slotStarts,
            excludeBookingId: null,
            cancellationToken);

        if (hasConflict)
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Conflict("slot.already_booked", "Khung giờ vừa có người đặt hoặc đang được giữ chỗ."));
        }

        var serviceSnapshots = new List<(Guid AddOnServiceId, string Name, string UnitLabel, decimal UnitPrice, int Quantity)>();
        if (request.Services is { Count: > 0 })
        {
            Guid[] requestedIds = request.Services.Select(s => s.AddOnServiceId).Distinct().ToArray();
            IReadOnlyList<AddOnService> activeServices =
                await bookingRepository.GetAddOnServicesByIdsAsync(requestedIds, cancellationToken);

            Dictionary<Guid, AddOnService> serviceMap = activeServices.ToDictionary(s => s.Id);
            foreach (BookingServiceInput item in request.Services)
            {
                if (!serviceMap.TryGetValue(item.AddOnServiceId, out AddOnService? entity))
                {
                    return Result.Failure<CreateBookingResponse>(
                        Error.NotFound("addon_service.not_found", "Dịch vụ đi kèm không tồn tại hoặc đã ngừng cung cấp."));
                }

                serviceSnapshots.Add((entity.Id, entity.Name, entity.UnitLabel, entity.UnitPrice, item.Quantity));
            }
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        decimal courtAmount = slotItems.Sum(x => x.UnitPrice);
        decimal servicesAmount = serviceSnapshots.Sum(x => x.UnitPrice * x.Quantity);
        decimal discountAmount = 0m;
        Guid? promotionId = null;
        string? promotionCodeSnapshot = null;

        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            string normalizedCode = request.PromotionCode.Trim().ToUpperInvariant();
            Promotion? promotion = await bookingRepository.GetPromotionByCodeAsync(normalizedCode, cancellationToken);
            if (promotion is null)
            {
                return Result.Failure<CreateBookingResponse>(
                    Error.Validation("promotion.not_found", "Mã khuyến mãi không tồn tại."));
            }

            Result<decimal> discountResult = promotion.CalculateDiscountAndConsume(
                courtAmount + servicesAmount,
                court.SportType,
                utcNow);

            if (discountResult.IsFailure)
            {
                return Result.Failure<CreateBookingResponse>(discountResult.Error);
            }

            discountAmount = discountResult.Value;
            promotionId = promotion.Id;
            promotionCodeSnapshot = promotion.Code;
        }

        Result<Booking> bookingResult = Booking.Create(
            customerId,
            court.Id,
            request.SlotDate,
            request.StartTime,
            endTime,
            request.PaymentMethod,
            slotItems,
            serviceSnapshots,
            promotionId,
            promotionCodeSnapshot,
            discountAmount,
            request.Note,
            request.IdempotencyKey,
            utcNow);

        if (bookingResult.IsFailure)
        {
            return Result.Failure<CreateBookingResponse>(bookingResult.Error);
        }

        Booking booking = bookingResult.Value;
        string? gatewayRef = request.PaymentMethod == PaymentMethod.Online
            ? $"MOCK-{booking.Id.ToString("N")[..12].ToUpperInvariant()}"
            : null;

        Result<PaymentTransaction> paymentResult = PaymentTransaction.CreatePending(
            booking.Id,
            booking.PaymentMethod,
            booking.TotalAmount,
            gatewayRef,
            request.IdempotencyKey);

        if (paymentResult.IsFailure)
        {
            return Result.Failure<CreateBookingResponse>(paymentResult.Error);
        }

        await bookingRepository.AddBookingAsync(booking, cancellationToken);
        await bookingRepository.AddPaymentTransactionAsync(paymentResult.Value, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (
            bookingRepository.IsUniqueSlotConstraintViolation(ex) ||
            bookingRepository.IsConcurrencyConflict(ex))
        {
            return Result.Failure<CreateBookingResponse>(
                Error.Conflict("slot.already_booked", "Khung giờ vừa có người khác đặt trùng. Vui lòng chọn giờ khác."));
        }

        string? paymentUrl = gatewayRef is not null
            ? paymentGateway.CreateMockPaymentUrl(booking.Id, booking.BookingCode, booking.TotalAmount, gatewayRef)
            : null;

        return Result.Success(new CreateBookingResponse(
            booking.Id,
            booking.BookingCode,
            booking.Status,
            booking.PaymentMethod,
            booking.CourtAmount,
            booking.ServicesAmount,
            booking.DiscountAmount,
            booking.TotalAmount,
            booking.PaymentExpiresAtUtc,
            paymentUrl));
    }
}
