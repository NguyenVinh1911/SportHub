using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SportHub.Application.Common.Interfaces;

namespace SportHub.Infrastructure.Email;

/// <summary>
/// Configuration for outbound SMTP delivery (e.g., Mailpit/MailHog in dev).
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool UseSmtp { get; set; }

    public string SmtpHost { get; set; } = "localhost";

    public int SmtpPort { get; set; } = 1025;

    public string FromEmail { get; set; } = "no-reply@sporthub.local";

    public string FromName { get; set; } = "SportHub";
}

/// <summary>
/// Sends email via SMTP when enabled, otherwise records structured metadata logs in development.
/// </summary>
public sealed class DevEmailSender(
    IOptions<EmailOptions> emailOptions,
    ILogger<DevEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _options = emailOptions.Value;

    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        if (!_options.UseSmtp)
        {
            logger.LogInformation(
                "Simulated email dispatched (Subject: {Subject}, Length: {BodyLength})",
                subject,
                htmlBody.Length);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_options.SmtpHost, _options.SmtpPort, SecureSocketOptions.None, cancellationToken);
        await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
