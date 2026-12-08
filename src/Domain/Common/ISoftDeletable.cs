namespace SportHub.Domain.Common;

/// <summary>
/// Contract for entities supporting soft deletion with UTC timestamp and actor tracking.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }

    DateTimeOffset? DeletedAtUtc { get; }

    string? DeletedBy { get; }

    void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy);
}
