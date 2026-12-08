using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class CourtConfiguration : IEntityTypeConfiguration<Court>
{
    public void Configure(EntityTypeBuilder<Court> builder)
    {
        builder.ToTable("Courts");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.SportType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.SlotMinutes)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.DeletedBy)
            .HasMaxLength(64);

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new { x.VenueId, x.SportType, x.Status });

        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasMany(x => x.OperatingSchedules)
            .WithOne()
            .HasForeignKey(s => s.CourtId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.OperatingSchedules)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PricingRules)
            .WithOne()
            .HasForeignKey(r => r.CourtId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.PricingRules)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.MaintenanceBlocks)
            .WithOne()
            .HasForeignKey(m => m.CourtId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.MaintenanceBlocks)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
