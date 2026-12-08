namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Payment gateway abstraction supporting mock/sandbox checkout URL generation and IPN verification.
/// </summary>
public interface IPaymentGateway
{
    string CreateMockPaymentUrl(Guid bookingId, string bookingCode, decimal amount, string gatewayRef);

    string ComputeMockSignature(string gatewayRef, decimal amount, string status);

    bool VerifyMockSignature(string gatewayRef, decimal amount, string status, string signature);
}
