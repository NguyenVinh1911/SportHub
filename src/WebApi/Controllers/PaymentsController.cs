using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Payments;
using SportHub.Application.Features.Payments.Commands.InitOnlinePayment;
using SportHub.Application.Features.Payments.Commands.ProcessMockIpn;
using SportHub.Domain.Common;
using SportHub.WebApi.Extensions;

namespace SportHub.WebApi.Controllers;

public sealed record MockGatewaySimulateBody(
    string GatewayRef,
    decimal Amount,
    string Status);

/// <summary>
/// Online payment initialization and mock IPN webhook endpoints.
/// </summary>
[ApiController]
[Route("api/v1/payments")]
[Authorize]
public sealed class PaymentsController(ISender sender, IPaymentGateway paymentGateway) : ControllerBase
{
    [HttpPost("online/init")]
    [ProducesResponseType(typeof(InitOnlinePaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InitOnlinePayment(
        [FromBody] InitOnlinePaymentCommand command,
        CancellationToken cancellationToken)
    {
        Result<InitOnlinePaymentResponse> result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("ipn/mock")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProcessIpnResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessMockIpn(
        [FromBody] ProcessMockIpnCommand command,
        CancellationToken cancellationToken)
    {
        Result<ProcessIpnResponse> result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("mock/simulate")]
    [ProducesResponseType(typeof(ProcessIpnResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SimulateMockGateway(
        [FromBody] MockGatewaySimulateBody body,
        CancellationToken cancellationToken)
    {
        string signature = paymentGateway.ComputeMockSignature(body.GatewayRef, body.Amount, body.Status);
        Result<ProcessIpnResponse> result = await sender.Send(
            new ProcessMockIpnCommand(
                body.GatewayRef,
                body.Amount,
                body.Status,
                signature,
                $"Simulated via MockGateway UI ({body.Status})"),
            cancellationToken);

        return result.ToActionResult(this);
    }
}
