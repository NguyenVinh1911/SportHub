using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Bookings;
using SportHub.Application.Features.Staff.Commands.BookingLifecycle;
using SportHub.Application.Features.Staff.Commands.CourtMaintenance;
using SportHub.Application.Features.Staff.Commands.HandleBookingChange;
using SportHub.Application.Features.Staff.Queries.GetStaffBookings;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

public sealed record ConfirmBookingBody(string? Note);

public sealed record RejectBookingBody(string Reason);

public sealed record NoShowBookingBody(string? Note);

public sealed record ApproveChangeBody(
    Guid ChangeRequestId,
    bool Approve = true,
    bool IsExceptionRefund100 = false,
    string? StaffNote = null);

public sealed record CreateMaintenanceBlockBody(
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string Reason,
    bool AutoCancelAffectedBookings = false);

public sealed record UpdateCourtStatusBody(CourtStatus Status);

/// <summary>
/// Staff operational workbench endpoints for booking lifecycle, change requests, and court maintenance.
/// </summary>
[ApiController]
[Route("api/v1/staff")]
[Authorize(Policy = "StaffOrAdmin")]
public sealed class StaffController(ISender sender) : ControllerBase
{
    [HttpGet("bookings")]
    [ProducesResponseType(typeof(PagedResult<StaffBookingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBookings(
        [FromQuery] BookingStatus? status,
        [FromQuery] DateOnly? date,
        [FromQuery] Guid? courtId,
        [FromQuery] string? search,
        [FromQuery] bool onlyPendingChanges = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<StaffBookingSummaryDto>> result = await sender.Send(
            new GetStaffBookingsQuery(status, date, courtId, search, onlyPendingChanges, page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(
        Guid id,
        [FromBody] ConfirmBookingBody? body,
        CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new ConfirmBookingCommand(id, body?.Note), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectBookingBody body,
        CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new RejectBookingCommand(id, body.Reason), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/check-in")]
    public async Task<IActionResult> CheckIn(Guid id, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new CheckInBookingCommand(id), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new CompleteBookingCommand(id), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/no-show")]
    public async Task<IActionResult> NoShow(
        Guid id,
        [FromBody] NoShowBookingBody? body,
        CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new MarkNoShowBookingCommand(id, body?.Note), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("bookings/{id:guid}/approve-change")]
    public async Task<IActionResult> ApproveChange(
        Guid id,
        [FromBody] ApproveChangeBody body,
        CancellationToken cancellationToken)
    {
        Result result = await sender.Send(
            new HandleBookingChangeCommand(
                id,
                body.ChangeRequestId,
                body.Approve,
                body.IsExceptionRefund100,
                body.StaffNote),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPost("courts/{courtId:guid}/maintenance-blocks")]
    [ProducesResponseType(typeof(MaintenanceActionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateMaintenanceBlock(
        Guid courtId,
        [FromBody] CreateMaintenanceBlockBody body,
        CancellationToken cancellationToken)
    {
        Result<MaintenanceActionResponse> result = await sender.Send(
            new CreateMaintenanceBlockCommand(
                courtId,
                body.StartAtUtc,
                body.EndAtUtc,
                body.Reason,
                body.AutoCancelAffectedBookings),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPatch("courts/{courtId:guid}/status")]
    [ProducesResponseType(typeof(MaintenanceActionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCourtStatus(
        Guid courtId,
        [FromBody] UpdateCourtStatusBody body,
        CancellationToken cancellationToken)
    {
        Result<MaintenanceActionResponse> result = await sender.Send(
            new UpdateCourtStatusCommand(courtId, body.Status),
            cancellationToken);

        return result.ToActionResult(this);
    }
}
