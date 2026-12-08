using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;
using SportHub.Domain.Common;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

/// <summary>
/// Public endpoint for browsing active booking add-on services.
/// </summary>
[ApiController]
[Route("api/v1/addon-services")]
[AllowAnonymous]
public sealed class AddOnServicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AddOnServiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAddOnServices(CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<AddOnServiceDto>> result = await sender.Send(
            new GetAddOnServicesQuery(),
            cancellationToken);

        return result.ToActionResult(this);
    }
}
