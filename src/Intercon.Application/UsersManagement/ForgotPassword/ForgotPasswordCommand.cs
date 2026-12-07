using System.Text.Encodings.Web;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Intercon.Application.UsersManagement.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : ICommand;

internal sealed class ForgotPasswordCommandHandler(
    UserManager<User> userManager,
    IIdentityService identityService,
    IEmailService emailService,
    ILogger<ForgotPasswordCommandHandler> logger) : ICommandHandler<ForgotPasswordCommand>
{
    public async Task Handle(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return;
        }

        var user = await userManager.FindByEmailAsync(command.Email);

        if (user is null)
        {
            return;
        }

        // Failures are swallowed so the response never reveals whether the account exists.
        try
        {
            var resetPasswordCode = await identityService.GenerateResetPasswordCodeAsync(user.Id);

            await emailService.SendEmailAsync(
                user.Email,
                $"{user.FirstName} {user.LastName}",
                "Reset Password",
                $"Your reset password code: {resetPasswordCode}. Use it on reset password page to reset your password.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not send the password reset email");
        }
    }
}
