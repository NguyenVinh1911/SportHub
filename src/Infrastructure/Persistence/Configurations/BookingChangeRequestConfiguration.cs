using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class BookingChangeRequestConfiguration : IEntityTypeConfiguration<BookingChangeRequest>
{
    public void Configure(EntityTypeBuilder<BookingChangeRequest> builder)
    {
        builder.ToTable("BookingChangeRequests");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(400).IsRequired();
        builder.Property(x => x.StaffNote).HasMaxLength(400);
        builder.Property(x => x.RefundPercent).HasPrecision(5, 2);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.BookingId, x.Status });
    }
}
