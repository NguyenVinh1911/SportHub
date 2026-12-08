using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Models;
using SportHub.Application.Features.Venues.Queries.GetDistricts;
using SportHub.Application.Features.Venues.Queries.GetVenues;
using SportHub.Domain.Common;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

/// <summary>
/// Public endpoints for browsing active SportHub venues and districts.
/// </summary>
[ApiController]
[Route("api/v1/venues")]
[AllowAnonymous]
public sealed class VenuesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<VenueSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetVenues(
        [FromQuery] string? district,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<VenueSummaryDto>> result = await sender.Send(
            new GetVenuesQuery(district, search, page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("districts")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDistricts(CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<string>> result = await sender.Send(new GetDistrictsQuery(), cancellationToken);
        return result.ToActionResult(this);
    }
}
