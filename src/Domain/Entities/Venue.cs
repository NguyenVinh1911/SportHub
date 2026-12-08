using SportHub.Domain.Common;
using SportHub.Domain.Enums;

namespace SportHub.Domain.Entities;

/// <summary>
/// Sport facility branch/complex aggregating courts, schedules, and pricing configuration.
/// </summary>
public sealed class Venue : BaseAuditableEntity, ISoftDeletable
{
    private readonly List<Court> _courts = [];

    private Venue()
    {
    }

    private Venue(
        Guid id,
        string name,
        string address,
        string district,
        string? description,
        string? phoneNumber,
        bool isActive) : base(id)
    {
        Name = name;
        Address = address;
        District = district;
        Description = description;
        PhoneNumber = phoneNumber;
        IsActive = isActive;
    }

    public string Name { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public string District { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string? PhoneNumber { get; private set; }

    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    public IReadOnlyCollection<Court> Courts => _courts.AsReadOnly();

    public static Result<Venue> Create(
        string name,
        string address,
        string district,
        string? description = null,
        string? phoneNumber = null,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Venue>(
                Error.Validation("venue.name.required", "Tên cụm sân không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            return Result.Failure<Venue>(
                Error.Validation("venue.address.required", "Địa chỉ cụm sân không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(district))
        {
            return Result.Failure<Venue>(
                Error.Validation("venue.district.required", "Khu vực/Quận không được để trống."));
        }

        return Result.Success(new Venue(
            id ?? Guid.NewGuid(),
            name.Trim(),
            address.Trim(),
            district.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            isActive: true));
    }

    public Result Update(
        string name,
        string address,
        string district,
        string? description,
        string? phoneNumber,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(
                Error.Validation("venue.name.required", "Tên cụm sân không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            return Result.Failure(
                Error.Validation("venue.address.required", "Địa chỉ cụm sân không được để trống."));
        }

        if (string.IsNullOrWhiteSpace(district))
        {
            return Result.Failure(
                Error.Validation("venue.district.required", "Khu vực/Quận không được để trống."));
        }

        Name = name.Trim();
        Address = address.Trim();
        District = district.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        IsActive = isActive;

        return Result.Success();
    }

    public Result<Court> AddCourt(
        string name,
        SportType sportType,
        int slotMinutes = 30,
        string? description = null,
        Guid? courtId = null)
    {
        if (_courts.Any(c => !c.IsDeleted && string.Equals(c.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure<Court>(
                Error.Conflict("court.name.duplicate", "Tên sân đã tồn tại trong cụm sân này."));
        }

        Result<Court> courtResult = Court.Create(Id, name, sportType, slotMinutes, description, courtId);
        if (courtResult.IsFailure)
        {
            return courtResult;
        }

        _courts.Add(courtResult.Value);
        return courtResult;
    }

    public void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAtUtc = deletedAtUtc;
        DeletedBy = deletedBy;
    }
}
