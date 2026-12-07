namespace Intercon.Application.Abstractions;

public interface IEmailService
{
    Task SendPasswordResetCodeAsync(string recipientEmail, string recipientName, string code);

    Task SendPasswordResetSuccessAsync(string recipientEmail, string recipientName);
}
