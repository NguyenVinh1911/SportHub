using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SportHub.Application.Common.Interfaces;
using SportHub.Infrastructure.Identity;

namespace SportHub.Infrastructure.Payments;

/// <summary>
/// Sandbox/Mock payment gateway generating signed checkout links and verifying IPN callbacks.
/// </summary>
public sealed class MockPaymentGateway(IOptions<JwtOptions> jwtOptions) : IPaymentGateway
{
    private readonly string _signingSecret = jwtOptions.Value.SecretKey;

    public string CreateMockPaymentUrl(Guid bookingId, string bookingCode, decimal amount, string gatewayRef)
    {
        string sig = ComputeMockSignature(gatewayRef, amount, "SUCCEEDED");
        string amountStr = amount.ToString("0.##", CultureInfo.InvariantCulture);
        return $"/payments/mock-gateway?bookingId={bookingId}&bookingCode={Uri.EscapeDataString(bookingCode)}&gatewayRef={Uri.EscapeDataString(gatewayRef)}&amount={amountStr}&sig={Uri.EscapeDataString(sig)}";
    }

    public string ComputeMockSignature(string gatewayRef, decimal amount, string status)
    {
        string payload = $"{gatewayRef}|{amount.ToString("0.##", CultureInfo.InvariantCulture)}|{status}";
        byte[] keyBytes = Encoding.UTF8.GetBytes(_signingSecret);
        byte[] hash = HMACSHA256.HashData(keyBytes, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool VerifyMockSignature(string gatewayRef, decimal amount, string status, string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        string expected = ComputeMockSignature(gatewayRef, amount, status);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant()));
    }
}
