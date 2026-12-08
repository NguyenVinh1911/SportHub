using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.Domain.Events;

namespace SportHub.Domain.Entities;

/// <summary>
/// Aggregate root representing a court reservation, locked slots, add-on snapshots, and change requests.
/// </summary>
public sealed class Booking : BaseAuditableEntity
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    private readonly List<BookingSlot> _slots = [];
    private readonly List<BookingServiceItem> _serviceItems = [];
    private readonly List<BookingChangeRequest> _changeRequests = [];
    private readonly List<BookingStatusHistory> _statusHistories = [];

    private Booking()
    {
    }

    private Booking(
        Guid id,
        string bookingCode,
        Guid customerId,
        Guid courtId,
        DateOnly slotDate,
        TimeOnly startTime,
        TimeOnly endTime,
        BookingStatus status,
        PaymentMethod paymentMethod,
        decimal courtAmount,
        decimal servicesAmount,
        decimal discountAmount,
        decimal totalAmount,
        Guid? promotionId,
        string? promotionCodeSnapshot,
        DateTimeOffset? paymentExpiresAtUtc,
        string? note,
        string? idempotencyKey) : base(id)
    {
        BookingCode = bookingCode;
        CustomerId = customerId;
        CourtId = courtId;
        SlotDate = slotDate;
        StartTime = startTime;
        EndTime = endTime;
        Status = status;
        PaymentMethod = paymentMethod;
        CourtAmount = courtAmount;
        ServicesAmount = servicesAmount;
        DiscountAmount = discountAmount;
        TotalAmount = totalAmount;
        PromotionId = promotionId;
        PromotionCodeSnapshot = promotionCodeSnapshot;
        PaymentExpiresAtUtc = paymentExpiresAtUtc;
        Note = note;
        IdempotencyKey = idempotencyKey;
    }

    public string BookingCode { get; private set; } = string.Empty;

    public Guid CustomerId { get; private set; }

    public Guid CourtId { get; private set; }

    public DateOnly SlotDate { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public BookingStatus Status { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }

    public decimal CourtAmount { get; private set; }

    public decimal ServicesAmount { get; private set; }

    public decimal DiscountAmount { get; private set; }

    public decimal TotalAmount { get; private set; }

    public Guid? PromotionId { get; private set; }

    public string? PromotionCodeSnapshot { get; private set; }

    public DateTimeOffset? PaymentExpiresAtUtc { get; private set; }

    public int RescheduleCount { get; private set; }

    public string? Note { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public IReadOnlyCollection<BookingSlot> Slots => _slots.AsReadOnly();

    public IReadOnlyCollection<BookingServiceItem> ServiceItems => _serviceItems.AsReadOnly();

    public IReadOnlyCollection<BookingChangeRequest> ChangeRequests => _changeRequests.AsReadOnly();

    public IReadOnlyCollection<BookingStatusHistory> StatusHistories => _statusHistories.AsReadOnly();

    public static Result<Booking> Create(
        Guid customerId,
        Guid courtId,
        DateOnly slotDate,
        TimeOnly startTime,
        TimeOnly endTime,
        PaymentMethod paymentMethod,
        IReadOnlyList<(TimeOnly StartTime, decimal UnitPrice)> slotItems,
        IReadOnlyList<(Guid AddOnServiceId, string Name, string UnitLabel, decimal UnitPrice, int Quantity)> serviceItems,
        Guid? promotionId,
        string? promotionCodeSnapshot,
        decimal discountAmount,
        string? note,
        string? idempotencyKey,
        DateTimeOffset utcNow)
    {
        if (customerId == Guid.Empty)
        {
            return Result.Failure<Booking>(
                Error.Validation("booking.customer.required", "Khách hàng không hợp lệ."));
        }

        if (courtId == Guid.Empty)
        {
            return Result.Failure<Booking>(
                Error.Validation("booking.court.required", "Sân đặt không hợp lệ."));
        }

        int durationMinutes = (int)(endTime - startTime).TotalMinutes;
        if (durationMinutes < 60 || durationMinutes % 30 != 0)
        {
            return Result.Failure<Booking>(
                Error.Validation("booking.duration.invalid", "Thời lượng đặt sân phải tối thiểu 60 phút và chia hết cho 30 phút."));
        }

        if (slotItems.Count == 0)
        {
            return Result.Failure<Booking>(
                Error.Validation("booking.slots.required", "Phải chọn ít nhất một khung giờ trống."));
        }

        decimal courtAmount = decimal.Round(slotItems.Sum(x => x.UnitPrice), 2, MidpointRounding.AwayFromZero);
        decimal servicesAmount = decimal.Round(
            serviceItems.Sum(x => x.UnitPrice * x.Quantity),
            2,
            MidpointRounding.AwayFromZero);

        decimal subtotal = courtAmount + servicesAmount;
        decimal clampedDiscount = Math.Min(
            subtotal,
            Math.Max(0m, decimal.Round(discountAmount, 2, MidpointRounding.AwayFromZero)));
        decimal totalAmount = decimal.Round(subtotal - clampedDiscount, 2, MidpointRounding.AwayFromZero);

        BookingStatus initialStatus = paymentMethod == PaymentMethod.Online
            ? BookingStatus.PendingPayment
            : BookingStatus.PendingConfirmation;

        DateTimeOffset? expiresAtUtc = paymentMethod == PaymentMethod.Online
            ? utcNow.AddMinutes(15)
            : null;

        Guid bookingId = Guid.NewGuid();
        string bookingCode = GenerateBookingCode(slotDate, bookingId);

        var booking = new Booking(
            bookingId,
            bookingCode,
            customerId,
            courtId,
            slotDate,
            startTime,
            endTime,
            initialStatus,
            paymentMethod,
            courtAmount,
            servicesAmount,
            clampedDiscount,
            totalAmount,
            promotionId,
            promotionCodeSnapshot,
            expiresAtUtc,
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim());

        foreach ((TimeOnly slotStart, decimal unitPrice) in slotItems)
        {
            booking._slots.Add(new BookingSlot(bookingId, courtId, slotDate, slotStart, unitPrice));
        }

        foreach ((Guid addOnServiceId, string name, string unitLabel, decimal unitPrice, int quantity) in serviceItems)
        {
            booking._serviceItems.Add(new BookingServiceItem(
                bookingId,
                addOnServiceId,
                name,
                unitLabel,
                unitPrice,
                quantity));
        }

        booking._statusHistories.Add(new BookingStatusHistory(
            bookingId,
            fromStatus: null,
            initialStatus,
            paymentMethod == PaymentMethod.Online
                ? "Tạo đơn thanh toán online (giữ chỗ 15 phút)"
                : "Tạo đơn COD chờ nhân viên xác nhận",
            customerId.ToString(),
            utcNow));

        booking.RaiseDomainEvent(new BookingCreatedDomainEvent(
            bookingId,
            bookingCode,
            customerId,
            paymentMethod,
            expiresAtUtc,
            utcNow));

        return Result.Success(booking);
    }

    public Result Confirm(string actorId, DateTimeOffset utcNow, string? note = null)
    {
        if (Status is not (BookingStatus.PendingConfirmation or BookingStatus.PendingPayment))
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ xác nhận được đơn đang chờ duyệt hoặc chờ thanh toán."));
        }

        BookingStatus fromStatus = Status;
        Status = BookingStatus.Confirmed;
        PaymentExpiresAtUtc = null;

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            fromStatus,
            BookingStatus.Confirmed,
            note ?? "Đã xác nhận đặt sân",
            actorId,
            utcNow));

        RaiseDomainEvent(new BookingConfirmedDomainEvent(Id, BookingCode, CustomerId, utcNow));
        return Result.Success();
    }

    public Result Reject(string actorId, DateTimeOffset utcNow, string reason)
    {
        if (Status != BookingStatus.PendingConfirmation)
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ từ chối được đơn COD đang chờ xác nhận."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(
                Error.Validation("booking.reject_reason.required", "Vui lòng nhập lý do từ chối đơn."));
        }

        BookingStatus fromStatus = Status;
        Status = BookingStatus.Rejected;
        ReleaseAllSlots();

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            fromStatus,
            BookingStatus.Rejected,
            reason,
            actorId,
            utcNow));

        return Result.Success();
    }

    public Result MarkExpired(DateTimeOffset utcNow, string? note = null)
    {
        if (Status != BookingStatus.PendingPayment)
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ đơn chờ thanh toán online mới có thể hết hạn."));
        }

        BookingStatus fromStatus = Status;
        Status = BookingStatus.Expired;
        ReleaseAllSlots();

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            fromStatus,
            BookingStatus.Expired,
            note ?? "Hết hạn giữ chỗ 15 phút chưa thanh toán",
            "system",
            utcNow));

        return Result.Success();
    }

    public Result CheckIn(string actorId, DateTimeOffset utcNow)
    {
        if (Status != BookingStatus.Confirmed)
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ check-in được đơn đã xác nhận."));
        }

        Status = BookingStatus.CheckedIn;
        _statusHistories.Add(new BookingStatusHistory(
            Id,
            BookingStatus.Confirmed,
            BookingStatus.CheckedIn,
            "Khách đã check-in nhận sân",
            actorId,
            utcNow));

        return Result.Success();
    }

    public Result Complete(string actorId, DateTimeOffset utcNow)
    {
        if (Status != BookingStatus.CheckedIn)
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ hoàn tất được đơn đã check-in."));
        }

        Status = BookingStatus.Completed;
        _statusHistories.Add(new BookingStatusHistory(
            Id,
            BookingStatus.CheckedIn,
            BookingStatus.Completed,
            "Hoàn tất lượt sử dụng sân",
            actorId,
            utcNow));

        return Result.Success();
    }

    public Result MarkNoShow(string actorId, DateTimeOffset utcNow, string? note = null)
    {
        if (Status != BookingStatus.Confirmed)
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Chỉ đánh dấu no-show cho đơn đã xác nhận."));
        }

        Status = BookingStatus.NoShow;
        ReleaseAllSlots();

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            BookingStatus.Confirmed,
            BookingStatus.NoShow,
            note ?? "Khách không đến sân đúng giờ",
            actorId,
            utcNow));

        return Result.Success();
    }

    public Result<BookingChangeRequest?> RequestCancel(
        string actorId,
        DateTimeOffset utcNow,
        string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure<BookingChangeRequest?>(
                Error.Validation("booking.cancel_reason.required", "Vui lòng nhập lý do hủy đơn."));
        }

        if (Status is BookingStatus.PendingConfirmation or BookingStatus.PendingPayment)
        {
            BookingStatus fromStatus = Status;
            Status = BookingStatus.Cancelled;
            PaymentExpiresAtUtc = null;
            ReleaseAllSlots();

            _statusHistories.Add(new BookingStatusHistory(
                Id,
                fromStatus,
                BookingStatus.Cancelled,
                $"Khách tự hủy đơn trước khi xác nhận: {reason.Trim()}",
                actorId,
                utcNow));

            RaiseDomainEvent(new BookingCancelledDomainEvent(Id, BookingCode, CustomerId, 100m, reason.Trim(), utcNow));
            return Result.Success<BookingChangeRequest?>(null);
        }

        if (Status != BookingStatus.Confirmed)
        {
            return Result.Failure<BookingChangeRequest?>(
                Error.Conflict("booking.invalid_transition", "Trạng thái đơn hiện tại không cho phép hủy."));
        }

        if (_changeRequests.Any(r => r.Status == ChangeRequestStatus.Pending))
        {
            return Result.Failure<BookingChangeRequest?>(
                Error.Conflict("booking.change_request.pending", "Đơn này đang có yêu cầu hủy/đổi lịch chờ duyệt."));
        }

        decimal refundPercent = CalculateRefundPercent(utcNow);
        var request = new BookingChangeRequest(
            Id,
            BookingChangeType.Cancel,
            targetDate: null,
            targetStartTime: null,
            targetEndTime: null,
            reason.Trim(),
            refundPercent);

        _changeRequests.Add(request);
        return Result.Success<BookingChangeRequest?>(request);
    }

    public Result<BookingChangeRequest> RequestReschedule(
        DateOnly targetDate,
        TimeOnly targetStartTime,
        TimeOnly targetEndTime,
        string reason,
        DateTimeOffset utcNow)
    {
        if (Status != BookingStatus.Confirmed)
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Conflict("booking.invalid_transition", "Chỉ đổi lịch được đơn đã xác nhận."));
        }

        if (RescheduleCount >= 1)
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Conflict("booking.reschedule.limit_reached", "Mỗi đơn chỉ được đổi lịch miễn phí tối đa 1 lần."));
        }

        if (_changeRequests.Any(r => r.Status == ChangeRequestStatus.Pending))
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Conflict("booking.change_request.pending", "Đơn này đang có yêu cầu hủy/đổi lịch chờ duyệt."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Validation("booking.reschedule_reason.required", "Vui lòng nhập lý do đổi lịch."));
        }

        TimeSpan timeUntilStart = GetStartAtUtc() - utcNow;
        if (timeUntilStart < TimeSpan.FromHours(24))
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Validation("booking.reschedule.too_late", "Chỉ được yêu cầu đổi lịch trước giờ bắt đầu tối thiểu 24 giờ."));
        }

        int durationMinutes = (int)(targetEndTime - targetStartTime).TotalMinutes;
        if (durationMinutes < 60 || durationMinutes % 30 != 0)
        {
            return Result.Failure<BookingChangeRequest>(
                Error.Validation("booking.duration.invalid", "Khung giờ đổi mới phải tối thiểu 60 phút và chia hết cho 30 phút."));
        }

        var request = new BookingChangeRequest(
            Id,
            BookingChangeType.Reschedule,
            targetDate,
            targetStartTime,
            targetEndTime,
            reason.Trim(),
            refundPercent: 0m);

        _changeRequests.Add(request);
        return Result.Success(request);
    }

    public Result<decimal> ApproveCancelRequest(
        Guid changeRequestId,
        Guid staffId,
        DateTimeOffset utcNow,
        bool isExceptionRefund100,
        string? staffNote)
    {
        BookingChangeRequest? request = _changeRequests.FirstOrDefault(r =>
            r.Id == changeRequestId && r.Type == BookingChangeType.Cancel);

        if (request is null)
        {
            return Result.Failure<decimal>(
                Error.NotFound("booking.change_request.not_found", "Không tìm thấy yêu cầu hủy đơn."));
        }

        if (request.Status != ChangeRequestStatus.Pending)
        {
            return Result.Failure<decimal>(
                Error.Conflict("booking.change_request.already_handled", "Yêu cầu này đã được xử lý."));
        }

        decimal finalRefundPercent = isExceptionRefund100 ? 100m : request.RefundPercent;
        request.Approve(staffId, utcNow, finalRefundPercent, staffNote);

        BookingStatus fromStatus = Status;
        Status = BookingStatus.Cancelled;
        ReleaseAllSlots();

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            fromStatus,
            BookingStatus.Cancelled,
            staffNote ?? $"Đã duyệt hủy đơn (hoàn {finalRefundPercent:0}%)",
            staffId.ToString(),
            utcNow));

        RaiseDomainEvent(new BookingCancelledDomainEvent(Id, BookingCode, CustomerId, finalRefundPercent, request.Reason, utcNow));
        return Result.Success(finalRefundPercent);
    }

    public Result ApproveRescheduleRequest(
        Guid changeRequestId,
        Guid staffId,
        DateTimeOffset utcNow,
        DateOnly newDate,
        TimeOnly newStartTime,
        TimeOnly newEndTime,
        IReadOnlyList<(TimeOnly StartTime, decimal UnitPrice)> newSlotItems,
        string? staffNote)
    {
        BookingChangeRequest? request = _changeRequests.FirstOrDefault(r =>
            r.Id == changeRequestId && r.Type == BookingChangeType.Reschedule);

        if (request is null)
        {
            return Result.Failure(
                Error.NotFound("booking.change_request.not_found", "Không tìm thấy yêu cầu đổi lịch."));
        }

        if (request.Status != ChangeRequestStatus.Pending)
        {
            return Result.Failure(
                Error.Conflict("booking.change_request.already_handled", "Yêu cầu này đã được xử lý."));
        }

        request.Approve(staffId, utcNow, overrideRefundPercent: null, staffNote);

        ReleaseAllSlots();
        foreach ((TimeOnly slotStart, decimal unitPrice) in newSlotItems)
        {
            _slots.Add(new BookingSlot(Id, CourtId, newDate, slotStart, unitPrice));
        }

        SlotDate = newDate;
        StartTime = newStartTime;
        EndTime = newEndTime;
        CourtAmount = decimal.Round(newSlotItems.Sum(x => x.UnitPrice), 2, MidpointRounding.AwayFromZero);
        TotalAmount = Math.Max(0m, decimal.Round(CourtAmount + ServicesAmount - DiscountAmount, 2, MidpointRounding.AwayFromZero));
        RescheduleCount++;

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            BookingStatus.Confirmed,
            BookingStatus.Confirmed,
            staffNote ?? $"Đã duyệt đổi lịch sang {newDate:yyyy-MM-dd} {newStartTime:HH:mm}-{newEndTime:HH:mm}",
            staffId.ToString(),
            utcNow));

        RaiseDomainEvent(new BookingRescheduledDomainEvent(Id, BookingCode, CustomerId, newDate, newStartTime, newEndTime, utcNow));
        return Result.Success();
    }

    public Result RejectChangeRequest(Guid changeRequestId, Guid staffId, DateTimeOffset utcNow, string? staffNote)
    {
        BookingChangeRequest? request = _changeRequests.FirstOrDefault(r => r.Id == changeRequestId);
        if (request is null)
        {
            return Result.Failure(
                Error.NotFound("booking.change_request.not_found", "Không tìm thấy yêu cầu hủy/đổi lịch."));
        }

        if (request.Status != ChangeRequestStatus.Pending)
        {
            return Result.Failure(
                Error.Conflict("booking.change_request.already_handled", "Yêu cầu này đã được xử lý."));
        }

        request.Reject(staffId, utcNow, staffNote);
        return Result.Success();
    }

    public Result ForceCancelForMaintenance(string actorId, DateTimeOffset utcNow, string reason)
    {
        if (Status is not (BookingStatus.PendingConfirmation or BookingStatus.PendingPayment or BookingStatus.Confirmed))
        {
            return Result.Failure(
                Error.Conflict("booking.invalid_transition", "Đơn không ở trạng thái có thể hủy ngoại lệ."));
        }

        BookingStatus fromStatus = Status;
        Status = BookingStatus.Cancelled;
        PaymentExpiresAtUtc = null;
        ReleaseAllSlots();

        _statusHistories.Add(new BookingStatusHistory(
            Id,
            fromStatus,
            BookingStatus.Cancelled,
            $"Hủy ngoại lệ do bảo trì/thời tiết (hoàn 100%): {reason}",
            actorId,
            utcNow));

        RaiseDomainEvent(new BookingCancelledDomainEvent(Id, BookingCode, CustomerId, 100m, reason, utcNow));
        return Result.Success();
    }

    public decimal CalculateRefundPercent(DateTimeOffset utcNow)
    {
        TimeSpan remaining = GetStartAtUtc() - utcNow;
        if (remaining >= TimeSpan.FromHours(24))
        {
            return 100m;
        }

        if (remaining >= TimeSpan.FromHours(4))
        {
            return 50m;
        }

        return 0m;
    }

    public DateTimeOffset GetStartAtUtc() =>
        new DateTimeOffset(SlotDate.ToDateTime(StartTime), VietnamOffset).ToUniversalTime();

    private void ReleaseAllSlots()
    {
        foreach (BookingSlot slot in _slots)
        {
            slot.Deactivate();
        }
    }

    private static string GenerateBookingCode(DateOnly date, Guid id)
    {
        string suffix = id.ToString("N")[..6].ToUpperInvariant();
        return $"SH-{date:yyyyMMdd}-{suffix}";
    }
}
