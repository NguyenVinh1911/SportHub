using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Discount campaign code supporting percentage or fixed VND discounts with usage caps and validity window.
/// </summary>
public sealed class Promotion : BaseAuditableEntity, ISoftDeletable
{
    private Promotion()
    {
    }

    private Promotion(
        Guid id,
        string code,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        decimal minOrderAmount,
        SportType? applicableSportType,
        int maxUses,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc) : base(id)
    {
        Code = code;
        Description = description;
        DiscountType = discountType;
        DiscountValue = discountValue;
        MinOrderAmount = minOrderAmount;
        ApplicableSportType = applicableSportType;
        MaxUses = maxUses;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DiscountType DiscountType { get; private set; }

    public decimal DiscountValue { get; private set; }

    public decimal MinOrderAmount { get; private set; }

    public SportType? ApplicableSportType { get; private set; }

    public int MaxUses { get; private set; }

    public int UsedCount { get; private set; }

    public DateTimeOffset StartAtUtc { get; private set; }

    public DateTimeOffset EndAtUtc { get; private set; }

    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    public static Result<Promotion> Create(
        string code,
        DiscountType discountType,
        decimal discountValue,
        int maxUses,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        decimal minOrderAmount = 0m,
        SportType? applicableSportType = null,
        string? description = null,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure<Promotion>(
                Error.Validation("promotion.code.required", "Mã khuyến mãi không được để trống."));
        }

        if (discountValue <= 0m || (discountType == DiscountType.Percentage && discountValue > 100m))
        {
            return Result.Failure<Promotion>(
                Error.Validation("promotion.value.invalid", "Giá trị giảm giá không hợp lệ."));
        }

        if (minOrderAmount < 0m)
        {
            return Result.Failure<Promotion>(
                Error.Validation("promotion.min_order.invalid", "Giá trị đơn tối thiểu không được âm."));
        }

        if (maxUses <= 0)
        {
            return Result.Failure<Promotion>(
                Error.Validation("promotion.max_uses.invalid", "Số lượt sử dụng tối đa phải lớn hơn 0."));
        }

        if (startAtUtc >= endAtUtc)
        {
            return Result.Failure<Promotion>(
                Error.Validation("promotion.window.invalid", "Thời gian bắt đầu phải trước thời gian kết thúc."));
        }

        return Result.Success(new Promotion(
            id ?? Guid.NewGuid(),
            code.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            discountType,
            decimal.Round(discountValue, 2, MidpointRounding.AwayFromZero),
            decimal.Round(minOrderAmount, 2, MidpointRounding.AwayFromZero),
            applicableSportType,
            maxUses,
            startAtUtc,
            endAtUtc));
    }

    public Result Update(
        string? description,
        DiscountType discountType,
        decimal discountValue,
        int maxUses,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        decimal minOrderAmount,
        SportType? applicableSportType,
        bool isActive)
    {
        if (discountValue <= 0m || (discountType == DiscountType.Percentage && discountValue > 100m))
        {
            return Result.Failure(
                Error.Validation("promotion.value.invalid", "Giá trị giảm giá không hợp lệ."));
        }

        if (minOrderAmount < 0m)
        {
            return Result.Failure(
                Error.Validation("promotion.min_order.invalid", "Giá trị đơn tối thiểu không được âm."));
        }

        if (maxUses < UsedCount || maxUses <= 0)
        {
            return Result.Failure(
                Error.Validation("promotion.max_uses.invalid", "Hạn mức sử dụng phải lớn hơn hoặc bằng số lượt đã dùng."));
        }

        if (startAtUtc >= endAtUtc)
        {
            return Result.Failure(
                Error.Validation("promotion.window.invalid", "Thời gian bắt đầu phải trước thời gian kết thúc."));
        }

        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        DiscountType = discountType;
        DiscountValue = decimal.Round(discountValue, 2, MidpointRounding.AwayFromZero);
        MaxUses = maxUses;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        MinOrderAmount = decimal.Round(minOrderAmount, 2, MidpointRounding.AwayFromZero);
        ApplicableSportType = applicableSportType;
        IsActive = isActive;

        return Result.Success();
    }

    public Result<decimal> CalculateDiscountAndConsume(
        decimal subtotalAmount,
        SportType sportType,
        DateTimeOffset utcNow)
    {
        if (!IsActive || IsDeleted)
        {
            return Result.Failure<decimal>(
                Error.Validation("promotion.ineligible", "Mã khuyến mãi hiện không khả dụng."));
        }

        if (utcNow < StartAtUtc || utcNow > EndAtUtc)
        {
            return Result.Failure<decimal>(
                Error.Validation("promotion.expired", "Mã khuyến mãi đã hết hạn hoặc chưa đến thời gian áp dụng."));
        }

        if (UsedCount >= MaxUses)
        {
            return Result.Failure<decimal>(
                Error.Validation("promotion.exhausted", "Mã khuyến mãi đã hết lượt sử dụng."));
        }

        if (ApplicableSportType.HasValue && ApplicableSportType.Value != sportType)
        {
            return Result.Failure<decimal>(
                Error.Validation("promotion.sport_mismatch", "Mã khuyến mãi không áp dụng cho môn thể thao này."));
        }

        if (subtotalAmount < MinOrderAmount)
        {
            return Result.Failure<decimal>(
                Error.Validation("promotion.min_order_not_met", "Đơn đặt sân chưa đạt giá trị tối thiểu để áp mã."));
        }

        decimal rawDiscount = DiscountType == DiscountType.Percentage
            ? subtotalAmount * (DiscountValue / 100m)
            : DiscountValue;

        decimal capped = Math.Min(
            subtotalAmount,
            decimal.Round(rawDiscount, 2, MidpointRounding.AwayFromZero));

        UsedCount++;
        return Result.Success(capped);
    }

    public void ReleaseUsage()
    {
        if (UsedCount > 0)
        {
            UsedCount--;
        }
    }

    public void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAtUtc = deletedAtUtc;
        DeletedBy = deletedBy;
    }
}
