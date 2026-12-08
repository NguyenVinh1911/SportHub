using FluentAssertions;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;

namespace SportHub.Infrastructure.IntegrationTests.Persistence;

public sealed class AuditableEntityTests
{
    private sealed class SampleEntity : BaseAuditableEntity;

    [Fact]
    public void SetCreatedAndUpdatedAudit_StoresUtcTimestampsAndActors()
    {
        var entity = new SampleEntity();
        var createdAt = new DateTimeOffset(2026, 12, 8, 4, 0, 0, TimeSpan.Zero);
        var updatedAt = createdAt.AddHours(1);

        entity.SetCreatedAudit(createdAt, "user-1");
        entity.SetUpdatedAudit(updatedAt, "user-2");

        entity.CreatedAtUtc.Should().Be(createdAt);
        entity.CreatedBy.Should().Be("user-1");
        entity.UpdatedAtUtc.Should().Be(updatedAt);
        entity.UpdatedBy.Should().Be("user-2");
        typeof(IApplicationDbContext).Should().NotBeNull();
    }
}
