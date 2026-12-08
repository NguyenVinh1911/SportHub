using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.ToTable("Venues");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Address)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.District)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(20);

        builder.Property(x => x.DeletedBy)
            .HasMaxLength(64);

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(64);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new { x.District, x.IsActive });

        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasMany(x => x.Courts)
            .WithOne()
            .HasForeignKey(c => c.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Courts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
