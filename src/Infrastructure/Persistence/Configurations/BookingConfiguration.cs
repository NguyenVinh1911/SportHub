using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.BookingCode)
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(x => x.BookingCode)
            .IsUnique();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.PaymentMethod)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CourtAmount).HasPrecision(18, 2);
        builder.Property(x => x.ServicesAmount).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);

        builder.Property(x => x.PromotionCodeSnapshot).HasMaxLength(32);
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(64);
        builder.Property(x => x.UpdatedBy).HasMaxLength(64);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.Status, x.PaymentExpiresAtUtc });
        builder.HasIndex(x => new { x.CustomerId, x.IdempotencyKey })
            .IsUnique()
            .HasFilter("\"IdempotencyKey\" IS NOT NULL");

        builder.HasMany(x => x.Slots)
            .WithOne()
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Slots).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.ServiceItems)
            .WithOne()
            .HasForeignKey(i => i.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.ServiceItems).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.ChangeRequests)
            .WithOne()
            .HasForeignKey(c => c.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.ChangeRequests).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.StatusHistories)
            .WithOne()
            .HasForeignKey(h => h.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.StatusHistories).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
