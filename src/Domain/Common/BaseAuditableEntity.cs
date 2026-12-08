namespace SportHub.Domain.Common;

/// <summary>
/// Base entity tracking UTC audit metadata and optimistic concurrency token.
/// </summary>
public abstract class BaseAuditableEntity : BaseEntity
{
    protected BaseAuditableEntity()
    {
    }

    protected BaseAuditableEntity(Guid id) : base(id)
    {
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public string? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public string? UpdatedBy { get; private set; }

    public uint RowVersion { get; private set; }

    public void SetCreatedAudit(DateTimeOffset createdAtUtc, string? createdBy)
    {
        CreatedAtUtc = createdAtUtc;
        CreatedBy = createdBy;
    }

    public void SetUpdatedAudit(DateTimeOffset updatedAtUtc, string? updatedBy)
    {
        UpdatedAtUtc = updatedAtUtc;
        UpdatedBy = updatedBy;
    }
}
