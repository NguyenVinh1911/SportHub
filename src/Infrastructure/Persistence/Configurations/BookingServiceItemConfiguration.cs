using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class BookingServiceItemConfiguration : IEntityTypeConfiguration<BookingServiceItem>
{
    public void Configure(EntityTypeBuilder<BookingServiceItem> builder)
    {
        builder.ToTable("BookingServiceItems");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ServiceNameSnapshot).HasMaxLength(120).IsRequired();
        builder.Property(x => x.UnitLabelSnapshot).HasMaxLength(40).IsRequired();
        builder.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2).IsRequired();
    }
}
