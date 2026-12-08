using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class CourtMaintenanceBlockConfiguration : IEntityTypeConfiguration<CourtMaintenanceBlock>
{
    public void Configure(EntityTypeBuilder<CourtMaintenanceBlock> builder)
    {
        builder.ToTable("CourtMaintenanceBlocks");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Reason)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new { x.CourtId, x.StartAtUtc, x.EndAtUtc });
    }
}
