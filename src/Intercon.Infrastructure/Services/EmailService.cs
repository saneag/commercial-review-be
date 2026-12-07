using Intercon.Application.Abstractions;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Services.Emails;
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

    public Task SendPasswordResetCodeAsync(string recipientEmail, string recipientName, string code) =>
        SendAsync(recipientEmail, recipientName,
            EmailTemplates.BuildPasswordResetCode(recipientName, recipientEmail, code, _emailSettings.WebUrl));

    public Task SendPasswordResetSuccessAsync(string recipientEmail, string recipientName) =>
        SendAsync(recipientEmail, recipientName,
            EmailTemplates.BuildPasswordResetSuccess(recipientName, _emailSettings.WebUrl));

    private async Task SendAsync(string recipientEmail, string recipientName, EmailContent content)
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

        var emailMessage = CreateEmailMessage(_emailSettings.Sender, recipientEmail, recipientName, content);

        _logger.LogInformation("Sending email with subject {Subject}", content.Subject);

        var response = await client.SendAsync(new SendRequest(emailMessage));

        _logger.LogInformation($"Response: {response}");

        await client.DisconnectAsync(true);
    }

    // 465 uses implicit TLS; every other port (587) upgrades with STARTTLS.
    public static SecureSocketOptions GetSecureSocketOptions(int port) =>
        port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

    private MimeMessage CreateEmailMessage(string sender, string recipient, string recipientName, EmailContent content)
    {
        var mimeMail = new MimeMessage();

        mimeMail.From.Add(new MailboxAddress(_emailSettings.SenderName, sender));
        mimeMail.To.Add(new MailboxAddress(recipientName, recipient));
        mimeMail.Subject = content.Subject;
        mimeMail.Body = new BodyBuilder { TextBody = content.Text, HtmlBody = content.Html }.ToMessageBody();

        return mimeMail;
    }
}
