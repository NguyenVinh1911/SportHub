using SportHub.Domain.Common;
using SportHub.Domain.ValueObjects;

namespace SportHub.Domain.Entities;

/// <summary>
/// Optional add-on equipment or service offered alongside court bookings.
/// </summary>
public sealed class AddOnService : BaseAuditableEntity, ISoftDeletable
{
    private AddOnService()
    {
    }

    private AddOnService(
        Guid id,
        string name,
        string? description,
        string unitLabel,
        decimal unitPrice) : base(id)
    {
        Name = name;
        Description = description;
        UnitLabel = unitLabel;
        UnitPrice = unitPrice;
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string UnitLabel { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    public static Result<AddOnService> Create(
        string name,
        string unitLabel,
        decimal unitPrice,
        string? description = null,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<AddOnService>(
                Error.Validation("addon_service.name.required", "Tên dịch vụ không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(unitLabel))
        {
            return Result.Failure<AddOnService>(
                Error.Validation("addon_service.unit.required", "Đơn vị tính không được để trống."));
        }

        Result<Money> priceResult = Money.Create(unitPrice);
        if (priceResult.IsFailure)
        {
            return Result.Failure<AddOnService>(priceResult.Error);
        }

        return Result.Success(new AddOnService(
            id ?? Guid.NewGuid(),
            name.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            unitLabel.Trim(),
            priceResult.Value.Amount));
    }

    public Result Update(
        string name,
        string unitLabel,
        decimal unitPrice,
        string? description,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(
                Error.Validation("addon_service.name.required", "Tên dịch vụ không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(unitLabel))
        {
            return Result.Failure(
                Error.Validation("addon_service.unit.required", "Đơn vị tính không được để trống."));
        }

        Result<Money> priceResult = Money.Create(unitPrice);
        if (priceResult.IsFailure)
        {
            return Result.Failure(priceResult.Error);
        }

        Name = name.Trim();
        UnitLabel = unitLabel.Trim();
        UnitPrice = priceResult.Value.Amount;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;

        return Result.Success();
    }

    public void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAtUtc = deletedAtUtc;
        DeletedBy = deletedBy;
    }
}
