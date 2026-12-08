using Microsoft.EntityFrameworkCore;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Infrastructure.Persistence;

/// <summary>
/// Idempotently seeds sample SportHub venues, courts, operating schedules, pricing rules, and add-on services.
/// </summary>
public static class CatalogSeeder
{
    public static async Task SeedSampleCatalogAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Venues.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            Venue q10 = Venue.Create(
                "SportHub Quận 10",
                "12 Thành Thái, Phường 14, Quận 10, TP.HCM",
                "Quận 10",
                "Cụm sân cỏ nhân tạo chuẩn FIFA và sân cầu lông thảm Yonex có bãi giữ xe rộng.",
                "02838651234").Value;

            Court q10Football7 = q10.AddCourt(
                "Sân 7A",
                SportType.Football7,
                30,
                "Cỏ nhân tạo cao cấp, đèn LED chống chói, mái che khu chờ.").Value;
            ConfigureStandardScheduleAndPricing(q10Football7, 350000m, 500000m, 550000m);

            Court q10Football5 = q10.AddCourt(
                "Sân 5B",
                SportType.Football5,
                30,
                "Sân 5 người thoáng mát, phù hợp giao hữu văn phòng.").Value;
            ConfigureStandardScheduleAndPricing(q10Football5, 250000m, 380000m, 420000m);

            Court q10Badminton = q10.AddCourt(
                "Sân Cầu Lông A1",
                SportType.Badminton,
                60,
                "Thảm PVC chống trượt tiêu chuẩn thi đấu, trần cao 10m.").Value;
            ConfigureStandardScheduleAndPricing(q10Badminton, 90000m, 140000m, 160000m);

            Venue binhThanh = Venue.Create(
                "SportHub Bình Thạnh",
                "215 Xô Viết Nghệ Tĩnh, Phường 17, Bình Thạnh, TP.HCM",
                "Bình Thạnh",
                "Khu phức hợp bóng đá 11 người và bóng chuyền trong nhà gần Hàng Xanh.",
                "02835128899").Value;

            Court btFootball11 = binhThanh.AddCourt(
                "Sân 11A",
                SportType.Football11,
                60,
                "Sân 11 người tiêu chuẩn giải phong trào, có khán đài mini.").Value;
            ConfigureStandardScheduleAndPricing(btFootball11, 900000m, 1300000m, 1500000m);

            Court btVolleyball = binhThanh.AddCourt(
                "Sân Bóng Chuyền V1",
                SportType.Volleyball,
                60,
                "Sân bóng chuyền trong nhà mặt sàn gỗ tổng hợp.").Value;
            ConfigureStandardScheduleAndPricing(btVolleyball, 200000m, 300000m, 340000m);

            Venue thuDuc = Venue.Create(
                "SportHub Thủ Đức",
                "88 Võ Văn Ngân, Phường Bình Thọ, TP. Thủ Đức, TP.HCM",
                "TP. Thủ Đức",
                "Cụm sân trẻ trung gần Làng Đại học, mở cửa 06:00–22:00 mỗi ngày.",
                "02837224567").Value;

            Court tdBadminton = thuDuc.AddCourt(
                "Sân Cầu Lông T1",
                SportType.Badminton,
                30,
                "Đèn chiếu sáng đồng đều, hỗ trợ đặt tối thiểu 60 phút.").Value;
            ConfigureStandardScheduleAndPricing(tdBadminton, 80000m, 120000m, 140000m);

            Court tdFootball5 = thuDuc.AddCourt(
                "Sân 5C",
                SportType.Football5,
                30,
                "Mặt cỏ mới thay, có khu vực thay đồ và nước uống miễn phí.").Value;
            ConfigureStandardScheduleAndPricing(tdFootball5, 220000m, 350000m, 390000m);

            dbContext.Venues.AddRange(q10, binhThanh, thuDuc);
        }

        if (!await dbContext.AddOnServices.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            dbContext.AddOnServices.AddRange(
                AddOnService.Create("Thuê áo bib", "Bộ", 20000m, "Áo bib chia đội sạch sẽ (10 áo/bộ).").Value,
                AddOnService.Create("Nước suối thùng 24 chai", "Thùng", 120000m, "Nước suối ướp lạnh giao tận sân.").Value,
                AddOnService.Create("Thuê bóng thi đấu", "Trận", 30000m, "Bóng đá / bóng chuyền đạt chuẩn.").Value,
                AddOnService.Create("Thuê vợt cầu lông", "Cây", 40000m, "Vợt carbon kèm bao bảo vệ.").Value,
                AddOnService.Create("Trọng tài điều hành", "Trận", 200000m, "Trọng tài bán chuyên cho trận giao hữu.").Value);
        }

        if (!await dbContext.Promotions.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
            dbContext.Promotions.AddRange(
                Promotion.Create(
                    "GIAM10",
                    DiscountType.Percentage,
                    10m,
                    maxUses: 100,
                    startAtUtc: nowUtc.AddDays(-7),
                    endAtUtc: nowUtc.AddYears(1),
                    minOrderAmount: 100000m,
                    description: "Giảm 10% cho đơn đặt sân từ 100.000đ.").Value,
                Promotion.Create(
                    "CHAOBAN50K",
                    DiscountType.FixedAmount,
                    50000m,
                    maxUses: 50,
                    startAtUtc: nowUtc.AddDays(-7),
                    endAtUtc: nowUtc.AddYears(1),
                    minOrderAmount: 250000m,
                    description: "Giảm trực tiếp 50.000đ cho đơn từ 250.000đ.").Value);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void ConfigureStandardScheduleAndPricing(
        Court court,
        decimal weekdayOffPeakPrice,
        decimal weekdayPeakPrice,
        decimal weekendPrice)
    {
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            court.SetOperatingSchedule(day, new TimeOnly(6, 0), new TimeOnly(22, 0));
        }

        court.AddPricingRule(DayType.Weekday, new TimeOnly(6, 0), new TimeOnly(17, 0), weekdayOffPeakPrice);
        court.AddPricingRule(DayType.Weekday, new TimeOnly(17, 0), new TimeOnly(22, 0), weekdayPeakPrice);
        court.AddPricingRule(DayType.Weekend, new TimeOnly(6, 0), new TimeOnly(22, 0), weekendPrice);
    }
}
