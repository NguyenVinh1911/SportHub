using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Bookings;
using SportHub.Application.Features.Bookings.Commands.CreateBooking;
using SportHub.Application.Features.Bookings.Commands.RequestCancelBooking;
using SportHub.Application.Features.Bookings.Commands.RequestRescheduleBooking;
using SportHub.Application.Features.Bookings.Queries.GetBookingById;
using SportHub.Application.Features.Bookings.Queries.GetMyBookings;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

public sealed record CancelBookingBody(string Reason);

public sealed record RescheduleBookingBody(
    DateOnly TargetDate,
    TimeOnly TargetStartTime,
    TimeOnly TargetEndTime,
    string Reason);

/// <summary>
/// Customer booking creation, history, and cancel/reschedule request endpoints.
/// </summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
public sealed class BookingsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CreateBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBooking(
        [FromBody] CreateBookingCommand command,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        CreateBookingCommand effectiveCommand = string.IsNullOrWhiteSpace(command.IdempotencyKey) && !string.IsNullOrWhiteSpace(idempotencyKey)
            ? command with { IdempotencyKey = idempotencyKey }
            : command;

        Result<CreateBookingResponse> result = await sender.Send(effectiveCommand, cancellationToken);
        return result.ToActionResult(this, StatusCodes.Status201Created);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(PagedResult<BookingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyBookings(
        [FromQuery] BookingStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<BookingSummaryDto>> result = await sender.Send(
            new GetMyBookingsQuery(status, page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBookingById(Guid id, CancellationToken cancellationToken)
    {
        Result<BookingDetailDto> result = await sender.Send(new GetBookingByIdQuery(id), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/cancel-request")]
    [ProducesResponseType(typeof(CancelRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestCancel(
        Guid id,
        [FromBody] CancelBookingBody body,
        CancellationToken cancellationToken)
    {
        Result<CancelRequestResponse> result = await sender.Send(
            new RequestCancelBookingCommand(id, body.Reason),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/reschedule-request")]
    [ProducesResponseType(typeof(BookingChangeRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestReschedule(
        Guid id,
        [FromBody] RescheduleBookingBody body,
        CancellationToken cancellationToken)
    {
        Result<BookingChangeRequestDto> result = await sender.Send(
            new RequestRescheduleBookingCommand(id, body.TargetDate, body.TargetStartTime, body.TargetEndTime, body.Reason),
            cancellationToken);

        return result.ToActionResult(this);
    }
}
