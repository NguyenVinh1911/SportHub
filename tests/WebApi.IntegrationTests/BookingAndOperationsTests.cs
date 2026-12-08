using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Admin.Commands.Courts;
using SportHub.Application.Features.Admin.Commands.Promotions;
using SportHub.Application.Features.Admin.Commands.StaffAccounts;
using SportHub.Application.Features.Admin.Commands.Venues;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Commands.Register;
using SportHub.Application.Features.Bookings;
using SportHub.Application.Features.Bookings.Commands.CreateBooking;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourts;
using SportHub.Application.Features.Payments;
using SportHub.Application.Features.Payments.Commands.ProcessMockIpn;
using SportHub.Application.Features.Staff.Commands.CourtMaintenance;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;
using SportHub.Infrastructure.Identity;
using SportHub.Infrastructure.Payments;
using SportHub.Infrastructure.Persistence;

namespace SportHub.WebApi.IntegrationTests;

public sealed class BookingAndOperationsTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<(Guid CourtId, Guid AddOnServiceId)> EnsureCatalogAsync()
    {
        await factory.EnsureInitializedAsync();
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await CatalogSeeder.SeedSampleCatalogAsync(dbContext);

        Guid courtId = dbContext.Courts.First(c => c.Name == "Sân 7A").Id;
        Guid serviceId = dbContext.AddOnServices.First().Id;
        return (courtId, serviceId);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(UserRole role)
    {
        await factory.EnsureInitializedAsync();
        string email = $"{role.ToString().ToLowerInvariant()}.{Guid.NewGuid():N}@sporthub.vn";
        const string password = "SportHub123";

        if (role == UserRole.Customer)
        {
            HttpClient client = factory.CreateClient();
            HttpResponseMessage resp = await client.PostAsJsonAsync(
                "/api/v1/auth/register",
                new RegisterCommand("Khách Hàng Test", email, "0909111222", password),
                JsonOptions);
            resp.EnsureSuccessStatusCode();
            AuthResponse? auth = await resp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
            return client;
        }

        using (IServiceScope scope = factory.Services.CreateScope())
        {
            UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FullName = $"{role} Test",
                PhoneNumber = "0909333444",
                EmailConfirmed = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            IdentityResult res = await userManager.CreateAsync(user, password);
            res.Succeeded.Should().BeTrue();
            await userManager.AddToRoleAsync(user, role.ToString());
        }

        HttpClient staffClient = factory.CreateClient();
        HttpResponseMessage loginResp = await staffClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password },
            JsonOptions);
        loginResp.EnsureSuccessStatusCode();
        AuthResponse? loginAuth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginAuth!.AccessToken);
        return staffClient;
    }

    [Fact]
    public async Task CodBooking_PreventDoubleBooking_IdempotencyAndStaffLifecycle_Succeeds()
    {
        (Guid courtId, Guid serviceId) = await EnsureCatalogAsync();
        HttpClient customer1 = await CreateAuthenticatedClientAsync(UserRole.Customer);
        HttpClient customer2 = await CreateAuthenticatedClientAsync(UserRole.Customer);
        HttpClient staff = await CreateAuthenticatedClientAsync(UserRole.Staff);

        var targetDate = new DateOnly(2026, 12, 15);
        string idempotencyKey = Guid.NewGuid().ToString("N");

        var createRequest = new CreateBookingCommand(
            courtId,
            targetDate,
            new TimeOnly(18, 0),
            DurationMinutes: 60,
            PaymentMethod: PaymentMethod.Cod,
            PromotionCode: "GIAM10",
            Note: "Giao hữu tối thứ 3",
            Services: [new BookingServiceInput(serviceId, 2)],
            IdempotencyKey: idempotencyKey);

        HttpResponseMessage createResp = await customer1.PostAsJsonAsync("/api/v1/bookings", createRequest, JsonOptions);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        CreateBookingResponse? created = await createResp.Content.ReadFromJsonAsync<CreateBookingResponse>(JsonOptions);
        created.Should().NotBeNull();
        created!.Status.Should().Be(BookingStatus.PendingConfirmation);
        created.PaymentMethod.Should().Be(PaymentMethod.Cod);
        created.DiscountAmount.Should().BeGreaterThan(0m);

        // Idempotent retry returns the same booking
        HttpResponseMessage retryResp = await customer1.PostAsJsonAsync("/api/v1/bookings", createRequest, JsonOptions);
        retryResp.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateBookingResponse? retried = await retryResp.Content.ReadFromJsonAsync<CreateBookingResponse>(JsonOptions);
        retried!.BookingId.Should().Be(created.BookingId);

        // Overlapping booking by customer2 returns 409 Conflict
        HttpResponseMessage conflictResp = await customer2.PostAsJsonAsync(
            "/api/v1/bookings",
            createRequest with { IdempotencyKey = Guid.NewGuid().ToString("N"), PromotionCode = null },
            JsonOptions);
        conflictResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Anti-IDOR: customer2 cannot view customer1's booking
        HttpResponseMessage idorResp = await customer2.GetAsync($"/api/v1/bookings/{created.BookingId}");
        idorResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Availability shows 18:00 & 18:30 as Booked
        CourtAvailabilityDto? availability = await customer1.GetFromJsonAsync<CourtAvailabilityDto>(
            $"/api/v1/courts/{courtId}/availability?date={targetDate:yyyy-MM-dd}",
            JsonOptions);
        availability!.Slots.First(s => s.StartTime == new TimeOnly(18, 0)).Status.Should().Be(SlotAvailabilityStatus.Booked);

        // Staff Confirm -> CheckIn -> Complete
        (await staff.PostAsJsonAsync($"/api/v1/staff/bookings/{created.BookingId}/confirm", new { note = "OK" }, JsonOptions))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await staff.PostAsync($"/api/v1/staff/bookings/{created.BookingId}/check-in", null))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await staff.PostAsync($"/api/v1/staff/bookings/{created.BookingId}/complete", null))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        BookingDetailDto? detail = await customer1.GetFromJsonAsync<BookingDetailDto>(
            $"/api/v1/bookings/{created.BookingId}",
            JsonOptions);
        detail!.Status.Should().Be(BookingStatus.Completed);
        detail.PaymentStatus.Should().Be(PaymentStatus.Succeeded);
    }

    [Fact]
    public async Task OnlineBooking_MockIpnSuccessAndExpiryCleanup_WorksCorrectly()
    {
        (Guid courtId, _) = await EnsureCatalogAsync();
        HttpClient customer = await CreateAuthenticatedClientAsync(UserRole.Customer);

        var targetDate = new DateOnly(2026, 12, 16);
        HttpResponseMessage createResp = await customer.PostAsJsonAsync(
            "/api/v1/bookings",
            new CreateBookingCommand(courtId, targetDate, new TimeOnly(19, 0), 60, PaymentMethod.Online),
            JsonOptions);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateBookingResponse? created = await createResp.Content.ReadFromJsonAsync<CreateBookingResponse>(JsonOptions);
        created!.Status.Should().Be(BookingStatus.PendingPayment);
        created.PaymentExpiresAtUtc.Should().NotBeNull();

        HttpResponseMessage initResp = await customer.PostAsJsonAsync(
            "/api/v1/payments/online/init",
            new { bookingId = created.BookingId },
            JsonOptions);
        initResp.StatusCode.Should().Be(HttpStatusCode.OK);
        InitOnlinePaymentResponse? initData = await initResp.Content.ReadFromJsonAsync<InitOnlinePaymentResponse>(JsonOptions);

        // Invalid signature rejected
        HttpResponseMessage badIpn = await customer.PostAsJsonAsync(
            "/api/v1/payments/ipn/mock",
            new ProcessMockIpnCommand(initData!.GatewayRef, initData.Amount, "SUCCEEDED", "bad-sig"),
            JsonOptions);
        badIpn.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Valid signature transitions PendingPayment -> Confirmed
        using IServiceScope scope = factory.Services.CreateScope();
        IPaymentGateway gateway = scope.ServiceProvider.GetRequiredService<IPaymentGateway>();
        string validSig = gateway.ComputeMockSignature(initData.GatewayRef, initData.Amount, "SUCCEEDED");

        HttpResponseMessage okIpn = await customer.PostAsJsonAsync(
            "/api/v1/payments/ipn/mock",
            new ProcessMockIpnCommand(initData.GatewayRef, initData.Amount, "SUCCEEDED", validSig),
            JsonOptions);
        okIpn.StatusCode.Should().Be(HttpStatusCode.OK);
        ProcessIpnResponse? ipnResult = await okIpn.Content.ReadFromJsonAsync<ProcessIpnResponse>(JsonOptions);
        ipnResult!.BookingStatus.Should().Be(BookingStatus.Confirmed);
        ipnResult.PaymentStatus.Should().Be(PaymentStatus.Succeeded);

        // Test expiry cleanup on an expired online booking
        HttpResponseMessage expCreateResp = await customer.PostAsJsonAsync(
            "/api/v1/bookings",
            new CreateBookingCommand(courtId, targetDate, new TimeOnly(20, 0), 60, PaymentMethod.Online),
            JsonOptions);
        expCreateResp.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateBookingResponse? expBooking = await expCreateResp.Content.ReadFromJsonAsync<CreateBookingResponse>(JsonOptions);

        ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Booking tracked = dbContext.Bookings.First(b => b.Id == expBooking!.BookingId);
        dbContext.Entry(tracked).Property(nameof(Booking.PaymentExpiresAtUtc)).CurrentValue =
            DateTimeOffset.UtcNow.AddMinutes(-20);
        await dbContext.SaveChangesAsync();

        ExpiredBookingCleanupService cleanup = scope.ServiceProvider.GetRequiredService<ExpiredBookingCleanupService>();
        int released = await cleanup.ReleaseExpiredBookingsAsync(CancellationToken.None);
        released.Should().BeGreaterThanOrEqualTo(1);

        BookingDetailDto? expiredDetail = await customer.GetFromJsonAsync<BookingDetailDto>(
            $"/api/v1/bookings/{expBooking!.BookingId}",
            JsonOptions);
        expiredDetail!.Status.Should().Be(BookingStatus.Expired);
    }

    [Fact]
    public async Task CustomerRescheduleAndStaffMaintenanceAndAdminCrud_WorkEndToEnd()
    {
        (Guid courtId, _) = await EnsureCatalogAsync();
        HttpClient customer = await CreateAuthenticatedClientAsync(UserRole.Customer);
        HttpClient staff = await CreateAuthenticatedClientAsync(UserRole.Staff);
        HttpClient admin = await CreateAuthenticatedClientAsync(UserRole.Admin);

        // Customer cannot call Admin API
        (await customer.GetAsync("/api/v1/admin/reports/summary"))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Booking far in future (>= 24h) to test reschedule
        var futureDate = new DateOnly(2026, 12, 20);
        CreateBookingResponse? created = await (await customer.PostAsJsonAsync(
            "/api/v1/bookings",
            new CreateBookingCommand(courtId, futureDate, new TimeOnly(8, 0), 60, PaymentMethod.Cod),
            JsonOptions)).Content.ReadFromJsonAsync<CreateBookingResponse>(JsonOptions);

        (await staff.PostAsJsonAsync($"/api/v1/staff/bookings/{created!.BookingId}/confirm", new { }, JsonOptions))
            .EnsureSuccessStatusCode();

        HttpResponseMessage reschResp = await customer.PostAsJsonAsync(
            $"/api/v1/bookings/{created.BookingId}/reschedule-request",
            new
            {
                targetDate = futureDate,
                targetStartTime = new TimeOnly(10, 0),
                targetEndTime = new TimeOnly(11, 0),
                reason = "Đổi sang 10h"
            },
            JsonOptions);
        reschResp.StatusCode.Should().Be(HttpStatusCode.OK);
        BookingChangeRequestDto? changeReq = await reschResp.Content.ReadFromJsonAsync<BookingChangeRequestDto>(JsonOptions);

        (await staff.PostAsJsonAsync(
            $"/api/v1/staff/bookings/{created.BookingId}/approve-change",
            new { changeRequestId = changeReq!.Id, approve = true, staffNote = "Đồng ý đổi" },
            JsonOptions)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        BookingDetailDto? updatedDetail = await customer.GetFromJsonAsync<BookingDetailDto>(
            $"/api/v1/bookings/{created.BookingId}",
            JsonOptions);
        updatedDetail!.StartTime.Should().Be(new TimeOnly(10, 0));
        updatedDetail.RescheduleCount.Should().Be(1);

        // Staff maintenance block detects affected booking
        HttpResponseMessage maintResp = await staff.PostAsJsonAsync(
            $"/api/v1/staff/courts/{courtId}/maintenance-blocks",
            new
            {
                startAtUtc = new DateTimeOffset(2026, 12, 20, 2, 0, 0, TimeSpan.Zero), // 09:00 +07
                endAtUtc = new DateTimeOffset(2026, 12, 20, 5, 0, 0, TimeSpan.Zero),   // 12:00 +07
                reason = "Sửa lưới cầu môn",
                autoCancelAffectedBookings = false
            },
            JsonOptions);
        maintResp.StatusCode.Should().Be(HttpStatusCode.OK);
        MaintenanceActionResponse? maintData = await maintResp.Content.ReadFromJsonAsync<MaintenanceActionResponse>(JsonOptions);
        maintData!.AffectedBookings.Should().Contain(b => b.BookingId == created.BookingId);

        // Admin CRUD: Venue -> Court -> Promotion -> Staff -> Report
        HttpResponseMessage venueResp = await admin.PostAsJsonAsync(
            "/api/v1/admin/venues",
            new CreateVenueCommand("SportHub Gò Vấp", "99 Quang Trung", "Gò Vấp"),
            JsonOptions);
        venueResp.StatusCode.Should().Be(HttpStatusCode.Created);
        Guid venueId = await venueResp.Content.ReadFromJsonAsync<Guid>(JsonOptions);

        HttpResponseMessage courtResp = await admin.PostAsJsonAsync(
            "/api/v1/admin/courts",
            new CreateCourtCommand(venueId, "Sân GV-1", SportType.Badminton, 60, "Mới khai trương", 120000m),
            JsonOptions);
        courtResp.StatusCode.Should().Be(HttpStatusCode.Created);

        HttpResponseMessage promoResp = await admin.PostAsJsonAsync(
            "/api/v1/admin/promotions",
            new CreatePromotionCommand(
                "GOVAP20",
                DiscountType.Percentage,
                20m,
                50,
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(30)),
            JsonOptions);
        promoResp.StatusCode.Should().Be(HttpStatusCode.Created);

        HttpResponseMessage staffCreateResp = await admin.PostAsJsonAsync(
            "/api/v1/admin/staff-accounts",
            new CreateStaffAccountCommand("Nhân viên GV", $"nv.{Guid.NewGuid():N}@sporthub.vn", "0909555666", "StaffPass123"),
            JsonOptions);
        staffCreateResp.StatusCode.Should().Be(HttpStatusCode.Created);

        HttpResponseMessage reportResp = await admin.GetAsync("/api/v1/admin/reports/summary");
        reportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        AdminReportSummaryDto? report = await reportResp.Content.ReadFromJsonAsync<AdminReportSummaryDto>(JsonOptions);
        report!.TotalBookings.Should().BeGreaterThanOrEqualTo(1);
    }
}
