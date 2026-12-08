using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence.Configurations;

public sealed class OperatingScheduleConfiguration : IEntityTypeConfiguration<OperatingSchedule>
{
    public void Configure(EntityTypeBuilder<OperatingSchedule> builder)
    {
        builder.ToTable("OperatingSchedules");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.DayOfWeek)
            .IsRequired();

        builder.Property(x => x.OpenTime)
            .IsRequired();

        builder.Property(x => x.CloseTime)
            .IsRequired();

        builder.HasIndex(x => new { x.CourtId, x.DayOfWeek })
            .IsUnique();
    }
}
