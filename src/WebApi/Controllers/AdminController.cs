using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Admin;
using SportHub.Application.Features.Admin.Commands.Courts;
using SportHub.Application.Features.Admin.Commands.Promotions;
using SportHub.Application.Features.Admin.Commands.Services;
using SportHub.Application.Features.Admin.Commands.StaffAccounts;
using SportHub.Application.Features.Admin.Commands.Venues;
using SportHub.Application.Features.Admin.Queries.GetAdminReportSummary;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

public sealed record UpdateVenueBody(
    string Name,
    string Address,
    string District,
    string? Description,
    string? PhoneNumber,
    bool IsActive);

public sealed record UpdateCourtBody(
    string Name,
    SportType SportType,
    int SlotMinutes,
    string? Description,
    bool IsActive);

public sealed record UpsertScheduleBody(
    DayOfWeek DayOfWeek,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool IsClosed);

public sealed record UpdateServiceBody(
    string Name,
    string UnitLabel,
    decimal UnitPrice,
    string? Description,
    bool IsActive);

public sealed record UpdatePromotionBody(
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    int MaxUses,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    decimal MinOrderAmount,
    SportType? ApplicableSportType,
    bool IsActive);

public sealed record LockoutBody(bool IsLockedOut);

/// <summary>
/// Admin configuration endpoints for venues, courts, pricing, services, promotions, staff, and reports.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminController(ISender sender) : ControllerBase
{
    [HttpPost("venues")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateVenue([FromBody] CreateVenueCommand command, CancellationToken ct)
    {
        Result<Guid> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPut("venues/{id:guid}")]
    public async Task<IActionResult> UpdateVenue(Guid id, [FromBody] UpdateVenueBody body, CancellationToken ct)
    {
        Result result = await sender.Send(
            new UpdateVenueCommand(id, body.Name, body.Address, body.District, body.Description, body.PhoneNumber, body.IsActive),
            ct);
        return result.ToActionResult(this);
    }

    [HttpDelete("venues/{id:guid}")]
    public async Task<IActionResult> DeleteVenue(Guid id, CancellationToken ct)
    {
        Result result = await sender.Send(new DeleteVenueCommand(id), ct);
        return result.ToActionResult(this);
    }

    [HttpPost("courts")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCourt([FromBody] CreateCourtCommand command, CancellationToken ct)
    {
        Result<Guid> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPut("courts/{id:guid}")]
    public async Task<IActionResult> UpdateCourt(Guid id, [FromBody] UpdateCourtBody body, CancellationToken ct)
    {
        Result result = await sender.Send(
            new UpdateCourtCommand(id, body.Name, body.SportType, body.SlotMinutes, body.Description, body.IsActive),
            ct);
        return result.ToActionResult(this);
    }

    [HttpDelete("courts/{id:guid}")]
    public async Task<IActionResult> DeleteCourt(Guid id, CancellationToken ct)
    {
        Result result = await sender.Send(new DeleteCourtCommand(id), ct);
        return result.ToActionResult(this);
    }

    [HttpPut("courts/{id:guid}/schedules")]
    public async Task<IActionResult> UpsertSchedule(Guid id, [FromBody] UpsertScheduleBody body, CancellationToken ct)
    {
        Result result = await sender.Send(
            new UpsertCourtScheduleCommand(id, body.DayOfWeek, body.OpenTime, body.CloseTime, body.IsClosed),
            ct);
        return result.ToActionResult(this);
    }

    [HttpPost("pricing-rules")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddPricingRule([FromBody] AddPricingRuleCommand command, CancellationToken ct)
    {
        Result<Guid> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpGet("services")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminAddOnServiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetServices(CancellationToken ct)
    {
        Result<IReadOnlyList<AdminAddOnServiceDto>> result = await sender.Send(new GetAdminServicesQuery(), ct);
        return result.ToActionResult(this);
    }

    [HttpPost("services")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateService([FromBody] CreateAddOnServiceCommand command, CancellationToken ct)
    {
        Result<Guid> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPut("services/{id:guid}")]
    public async Task<IActionResult> UpdateService(Guid id, [FromBody] UpdateServiceBody body, CancellationToken ct)
    {
        Result result = await sender.Send(
            new UpdateAddOnServiceCommand(id, body.Name, body.UnitLabel, body.UnitPrice, body.Description, body.IsActive),
            ct);
        return result.ToActionResult(this);
    }

    [HttpDelete("services/{id:guid}")]
    public async Task<IActionResult> DeleteService(Guid id, CancellationToken ct)
    {
        Result result = await sender.Send(new DeleteAddOnServiceCommand(id), ct);
        return result.ToActionResult(this);
    }

    [HttpGet("promotions")]
    [ProducesResponseType(typeof(PagedResult<PromotionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPromotions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        Result<PagedResult<PromotionDto>> result = await sender.Send(new GetAdminPromotionsQuery(page, pageSize), ct);
        return result.ToActionResult(this);
    }

    [HttpPost("promotions")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePromotion([FromBody] CreatePromotionCommand command, CancellationToken ct)
    {
        Result<Guid> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPut("promotions/{id:guid}")]
    public async Task<IActionResult> UpdatePromotion(Guid id, [FromBody] UpdatePromotionBody body, CancellationToken ct)
    {
        Result result = await sender.Send(
            new UpdatePromotionCommand(
                id,
                body.Description,
                body.DiscountType,
                body.DiscountValue,
                body.MaxUses,
                body.StartAtUtc,
                body.EndAtUtc,
                body.MinOrderAmount,
                body.ApplicableSportType,
                body.IsActive),
            ct);
        return result.ToActionResult(this);
    }

    [HttpDelete("promotions/{id:guid}")]
    public async Task<IActionResult> DeletePromotion(Guid id, CancellationToken ct)
    {
        Result result = await sender.Send(new DeletePromotionCommand(id), ct);
        return result.ToActionResult(this);
    }

    [HttpGet("staff-accounts")]
    [ProducesResponseType(typeof(IReadOnlyList<StaffAccountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStaffAccounts(CancellationToken ct)
    {
        Result<IReadOnlyList<StaffAccountDto>> result = await sender.Send(new GetStaffAccountsQuery(), ct);
        return result.ToActionResult(this);
    }

    [HttpPost("staff-accounts")]
    [ProducesResponseType(typeof(StaffAccountDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateStaffAccount([FromBody] CreateStaffAccountCommand command, CancellationToken ct)
    {
        Result<StaffAccountDto> result = await sender.Send(command, ct);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpPatch("staff-accounts/{id:guid}/lockout")]
    public async Task<IActionResult> SetStaffLockout(Guid id, [FromBody] LockoutBody body, CancellationToken ct)
    {
        Result result = await sender.Send(new SetStaffLockoutCommand(id, body.IsLockedOut), ct);
        return result.ToActionResult(this);
    }

    [HttpGet("reports/summary")]
    [ProducesResponseType(typeof(AdminReportSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReportSummary(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken ct = default)
    {
        Result<AdminReportSummaryDto> result = await sender.Send(new GetAdminReportSummaryQuery(fromDate, toDate), ct);
        return result.ToActionResult(this);
    }
}
