namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Outbound email delivery service for booking confirmations and notifications.
/// </summary>
public interface IEmailSender
{
    Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken);
}
