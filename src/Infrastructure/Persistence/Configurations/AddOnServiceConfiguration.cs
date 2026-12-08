using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class AddOnServiceConfiguration : IEntityTypeConfiguration<AddOnService>
{
    public void Configure(EntityTypeBuilder<AddOnService> builder)
    {
        builder.ToTable("AddOnServices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.UnitLabel)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.UnitPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.DeletedBy)
            .HasMaxLength(64);

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
