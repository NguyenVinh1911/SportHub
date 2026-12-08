using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Courts.Queries.GetCourtAvailability;
using SportHub.Application.Features.Courts.Queries.GetCourtById;
using SportHub.Application.Features.Courts.Queries.GetCourts;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

/// <summary>
/// Public endpoints for searching courts, viewing details, and checking real-time slot availability.
/// </summary>
[ApiController]
[Route("api/v1/courts")]
[AllowAnonymous]
public sealed class CourtsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CourtSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCourts(
        [FromQuery] Guid? venueId,
        [FromQuery] string? district,
        [FromQuery] SportType? sportType,
        [FromQuery] DateOnly? date,
        [FromQuery] TimeOnly? fromTime,
        [FromQuery] TimeOnly? toTime,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<CourtSummaryDto>> result = await sender.Send(
            new GetCourtsQuery(venueId, district, sportType, date, fromTime, toTime, search, page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("{courtId:guid}")]
    [ProducesResponseType(typeof(CourtDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCourtById(
        Guid courtId,
        CancellationToken cancellationToken = default)
    {
        Result<CourtDetailDto> result = await sender.Send(new GetCourtByIdQuery(courtId), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{courtId:guid}/availability")]
    [ProducesResponseType(typeof(CourtAvailabilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCourtAvailability(
        Guid courtId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        DateOnly targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

        Result<CourtAvailabilityDto> result = await sender.Send(
            new GetCourtAvailabilityQuery(courtId, targetDate),
            cancellationToken);

        return result.ToActionResult(this);
    }
}
