using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.Domain.ValueObjects;

namespace SportHub.Domain.Entities;

/// <summary>
/// Individual playable court belonging to a venue with operating schedules, pricing rules, and maintenance blocks.
/// </summary>
public sealed class Court : BaseAuditableEntity, ISoftDeletable
{
    private readonly List<OperatingSchedule> _operatingSchedules = [];
    private readonly List<PricingRule> _pricingRules = [];
    private readonly List<CourtMaintenanceBlock> _maintenanceBlocks = [];

    private Court()
    {
    }

    private Court(
        Guid id,
        Guid venueId,
        string name,
        SportType sportType,
        int slotMinutes,
        string? description) : base(id)
    {
        VenueId = venueId;
        Name = name;
        SportType = sportType;
        SlotMinutes = slotMinutes;
        Description = description;
        Status = CourtStatus.Available;
        IsActive = true;
    }

    public Guid VenueId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public SportType SportType { get; private set; }

    public CourtStatus Status { get; private set; } = CourtStatus.Available;

    public int SlotMinutes { get; private set; } = 30;

    public string? Description { get; private set; }

    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    public IReadOnlyCollection<OperatingSchedule> OperatingSchedules => _operatingSchedules.AsReadOnly();

    public IReadOnlyCollection<PricingRule> PricingRules => _pricingRules.AsReadOnly();

    public IReadOnlyCollection<CourtMaintenanceBlock> MaintenanceBlocks => _maintenanceBlocks.AsReadOnly();

    internal static Result<Court> Create(
        Guid venueId,
        string name,
        SportType sportType,
        int slotMinutes,
        string? description,
        Guid? id = null)
    {
        if (venueId == Guid.Empty)
        {
            return Result.Failure<Court>(
                Error.Validation("court.venue.required", "Sân phải thuộc về một cụm sân hợp lệ."));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Court>(
                Error.Validation("court.name.required", "Tên sân không được để trống."));
        }

        if (slotMinutes is not (30 or 60))
        {
            return Result.Failure<Court>(
                Error.Validation("court.slot_minutes.invalid", "Bước slot chỉ hỗ trợ 30 hoặc 60 phút."));
        }

        return Result.Success(new Court(
            id ?? Guid.NewGuid(),
            venueId,
            name.Trim(),
            sportType,
            slotMinutes,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim()));
    }

    public Result Update(string name, SportType sportType, int slotMinutes, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(
                Error.Validation("court.name.required", "Tên sân không được để trống."));
        }

        if (slotMinutes is not (30 or 60))
        {
            return Result.Failure(
                Error.Validation("court.slot_minutes.invalid", "Bước slot chỉ hỗ trợ 30 hoặc 60 phút."));
        }

        Name = name.Trim();
        SportType = sportType;
        SlotMinutes = slotMinutes;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;

        return Result.Success();
    }

    public void SetStatus(CourtStatus status)
    {
        Status = status;
    }

    public Result<OperatingSchedule> SetOperatingSchedule(
        DayOfWeek dayOfWeek,
        TimeOnly openTime,
        TimeOnly closeTime,
        bool isClosed = false)
    {
        if (!isClosed)
        {
            Result<TimeRange> rangeResult = TimeRange.Create(openTime, closeTime);
            if (rangeResult.IsFailure)
            {
                return Result.Failure<OperatingSchedule>(rangeResult.Error);
            }

            if (rangeResult.Value.DurationMinutes < 60 || rangeResult.Value.DurationMinutes % SlotMinutes != 0)
            {
                return Result.Failure<OperatingSchedule>(
                    Error.Validation(
                        "schedule.duration.invalid",
                        "Giờ mở cửa phải tối thiểu 60 phút và chia hết cho bước slot của sân."));
            }
        }

        OperatingSchedule? existing = _operatingSchedules.FirstOrDefault(s => s.DayOfWeek == dayOfWeek);
        if (existing is not null)
        {
            existing.Update(openTime, closeTime, isClosed);
            return Result.Success(existing);
        }

        var schedule = new OperatingSchedule(Id, dayOfWeek, openTime, closeTime, isClosed);
        _operatingSchedules.Add(schedule);
        return Result.Success(schedule);
    }

    public Result<PricingRule> AddPricingRule(
        DayType dayType,
        TimeOnly startTime,
        TimeOnly endTime,
        decimal pricePerHour)
    {
        Result<TimeRange> rangeResult = TimeRange.Create(startTime, endTime);
        if (rangeResult.IsFailure)
        {
            return Result.Failure<PricingRule>(rangeResult.Error);
        }

        Result<Money> moneyResult = Money.Create(pricePerHour);
        if (moneyResult.IsFailure)
        {
            return Result.Failure<PricingRule>(moneyResult.Error);
        }

        TimeRange candidateRange = rangeResult.Value;
        bool hasOverlap = _pricingRules
            .Where(r => r.DayType == dayType)
            .Any(r => TimeRange.Create(r.StartTime, r.EndTime).Value.Overlaps(candidateRange));

        if (hasOverlap)
        {
            return Result.Failure<PricingRule>(
                Error.Conflict(
                    "pricing_rule.overlap",
                    "Khung giờ bảng giá bị chồng lấn với quy tắc giá đã có."));
        }

        var rule = new PricingRule(Id, dayType, startTime, endTime, moneyResult.Value.Amount);
        _pricingRules.Add(rule);
        return Result.Success(rule);
    }

    public Result<CourtMaintenanceBlock> AddMaintenanceBlock(
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        string reason)
    {
        if (startAtUtc >= endAtUtc)
        {
            return Result.Failure<CourtMaintenanceBlock>(
                Error.Validation("maintenance.time.invalid", "Thời điểm bắt đầu bảo trì phải trước thời điểm kết thúc."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure<CourtMaintenanceBlock>(
                Error.Validation("maintenance.reason.required", "Lý do khóa bảo trì không được để trống."));
        }

        var block = new CourtMaintenanceBlock(Id, startAtUtc, endAtUtc, reason.Trim());
        _maintenanceBlocks.Add(block);
        return Result.Success(block);
    }

    public decimal CalculateSlotPrice(DateOnly slotDate, TimeOnly slotStart)
    {
        DayType dayType = slotDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            ? DayType.Weekend
            : DayType.Weekday;

        PricingRule? rule = _pricingRules.FirstOrDefault(r =>
            r.DayType == dayType &&
            r.StartTime <= slotStart &&
            slotStart < r.EndTime);

        if (rule is null)
        {
            return 0m;
        }

        decimal ratio = SlotMinutes / 60m;
        return decimal.Round(rule.PricePerHour * ratio, 2, MidpointRounding.AwayFromZero);
    }

    public void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAtUtc = deletedAtUtc;
        DeletedBy = deletedBy;
    }
}
