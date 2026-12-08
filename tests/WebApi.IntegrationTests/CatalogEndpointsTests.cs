using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Application.Features.Courts.Queries.GetCourts;
using SportHub.Application.Features.Venues.Queries.GetVenues;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;
using SportHub.Infrastructure.Persistence;

namespace SportHub.WebApi.IntegrationTests;

public sealed class CatalogEndpointsTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task EnsureSampleCatalogSeededAsync()
    {
        await factory.EnsureInitializedAsync();
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await CatalogSeeder.SeedSampleCatalogAsync(dbContext);
    }

    [Fact]
    public async Task GetVenuesAndDistricts_ReturnsSeededCatalog()
    {
        await EnsureSampleCatalogSeededAsync();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage venuesResponse = await client.GetAsync("/api/v1/venues?page=1&pageSize=10");
        venuesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResult<VenueSummaryDto>? venues =
            await venuesResponse.Content.ReadFromJsonAsync<PagedResult<VenueSummaryDto>>(JsonOptions);

        venues.Should().NotBeNull();
        venues!.TotalCount.Should().BeGreaterThanOrEqualTo(3);

        HttpResponseMessage districtsResponse = await client.GetAsync("/api/v1/venues/districts");
        districtsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        List<string>? districts = await districtsResponse.Content.ReadFromJsonAsync<List<string>>(JsonOptions);

        districts.Should().Contain(["Bình Thạnh", "Quận 10", "TP. Thủ Đức"]);
    }

    [Fact]
    public async Task GetCourts_FilterBySportTypeAndDistrict_ReturnsMatchingCourts()
    {
        await EnsureSampleCatalogSeededAsync();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            "/api/v1/courts?sportType=Football7&district=Qu%E1%BA%ADn%2010&date=2026-12-10&fromTime=17:00&toTime=21:00");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResult<CourtSummaryDto>? result =
            await response.Content.ReadFromJsonAsync<PagedResult<CourtSummaryDto>>(JsonOptions);

        result.Should().NotBeNull();
        result!.Items.Should().ContainSingle(c => c.Name == "Sân 7A" && c.District == "Quận 10");
    }

    [Fact]
    public async Task GetCourtByIdAndAvailability_ExistingCourt_ReturnsDetailAndSlots()
    {
        await EnsureSampleCatalogSeededAsync();
        HttpClient client = factory.CreateClient();

        PagedResult<CourtSummaryDto>? courts = await client.GetFromJsonAsync<PagedResult<CourtSummaryDto>>(
            "/api/v1/courts?search=7A",
            JsonOptions);
        courts.Should().NotBeNull();
        Guid courtId = courts!.Items[0].Id;

        HttpResponseMessage detailResponse = await client.GetAsync($"/api/v1/courts/{courtId}");
        detailResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        CourtDetailDto? detail = await detailResponse.Content.ReadFromJsonAsync<CourtDetailDto>(JsonOptions);
        detail.Should().NotBeNull();
        detail!.OperatingSchedules.Should().HaveCount(7);
        detail.PricingRules.Should().HaveCount(3);

        HttpResponseMessage availabilityResponse = await client.GetAsync(
            $"/api/v1/courts/{courtId}/availability?date=2026-12-10");
        availabilityResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        CourtAvailabilityDto? availability =
            await availabilityResponse.Content.ReadFromJsonAsync<CourtAvailabilityDto>(JsonOptions);

        availability.Should().NotBeNull();
        availability!.IsClosed.Should().BeFalse();
        // 06:00 - 22:00 with 30-min slots = 32 slots
        availability.Slots.Should().HaveCount(32);
        availability.Slots.Should().AllSatisfy(s => s.Status.Should().Be(SlotAvailabilityStatus.Available));
    }

    [Fact]
    public async Task GetAddOnServices_ReturnsSeededServices()
    {
        await EnsureSampleCatalogSeededAsync();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/addon-services");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        List<AddOnServiceDto>? services = await response.Content.ReadFromJsonAsync<List<AddOnServiceDto>>(JsonOptions);
        services.Should().NotBeNull();
        services!.Count.Should().BeGreaterThanOrEqualTo(5);
    }

    [Fact]
    public async Task SoftDeleteCourt_ExcludesDeletedCourtFromCatalogQueries()
    {
        await EnsureSampleCatalogSeededAsync();
        Guid deletedCourtId;

        using (IServiceScope scope = factory.Services.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Venue venue = Venue.Create("Cụm Test Xóa", "1 Đường Test", "Quận 1").Value;
            Court court = venue.AddCourt("Sân Tạm", SportType.Badminton, 60).Value;
            deletedCourtId = court.Id;
            dbContext.Venues.Add(venue);
            await dbContext.SaveChangesAsync();

            dbContext.Courts.Remove(court);
            await dbContext.SaveChangesAsync();
        }

        HttpClient client = factory.CreateClient();
        HttpResponseMessage response = await client.GetAsync($"/api/v1/courts/{deletedCourtId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
