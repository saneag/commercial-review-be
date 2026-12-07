using Intercon.Application.Abstractions;
using Intercon.Infrastructure.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
#pragma warning disable CA2254

namespace Intercon.Infrastructure.Services;

public class EmailService(
    IOptions<EmailSettings> emailSettings,
    ILogger<EmailService> logger) : IEmailService
{
    private readonly EmailSettings _emailSettings = emailSettings.Value;
    private readonly ILogger<EmailService> _logger = logger;

    public async Task SendEmailAsync(string recipientEmail, string recipientName, string subject, string message)
    {
        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(
                _emailSettings.MailServer, _emailSettings.MailPort, GetSecureSocketOptions(_emailSettings.MailPort));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Can not connect to {Server}:{Port}", _emailSettings.MailServer, _emailSettings.MailPort);
            return;
        }
        try
        {
            await client.AuthenticateAsync(_emailSettings.Sender, _emailSettings.Password);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Can not authenticate with given credentials");
            return;
        }

        var emailMessage = CreateEmailMessage(_emailSettings.Sender, recipientEmail, recipientName, subject, message);

        _logger.LogInformation("Sending email with subject {Subject}", subject);

        var response = await client.SendAsync(new SendRequest(emailMessage));

        _logger.LogInformation($"Response: {response}");

        await client.DisconnectAsync(true);
    }

    // 465 uses implicit TLS; every other port (587) upgrades with STARTTLS.
    public static SecureSocketOptions GetSecureSocketOptions(int port) =>
        port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

    private MimeMessage CreateEmailMessage(string sender, string recipient, string recipientName, string subject, string message)
    {
        var mimeMail = new MimeMessage();

        mimeMail.From.Add(new MailboxAddress(_emailSettings.SenderName, sender));
        mimeMail.To.Add(new MailboxAddress(recipientName, recipient));
        mimeMail.Subject = subject;
        mimeMail.Body = new TextPart(MimeKit.Text.TextFormat.Html)
        {
            Text = message
        };

        return mimeMail;
    }
}
