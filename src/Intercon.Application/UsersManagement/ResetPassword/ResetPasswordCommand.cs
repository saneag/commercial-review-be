using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using ValidationException = Intercon.Application.CustomExceptions.ValidationException;

namespace Intercon.Application.UsersManagement.ResetPassword;

public sealed record ResetPasswordCommand(ResetPasswordRequest ResetPasswordRequest) : ICommand;

internal sealed class ResetPasswordCommandHandler(UserManager<User> userManager, IIdentityService identityService, IEmailService emailService) : ICommandHandler<ResetPasswordCommand>
{
    public const string InvalidCodeMessage = "Invalid or expired reset password code";

    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.ResetPasswordRequest.Email);

        // An unknown email and a wrong code produce the same answer.
        if (user is null
            || !await identityService.VerifyResetPasswordCode(user.Id, request.ResetPasswordRequest.ResetPasswordCode, consume: true))
        {
            throw new ValidationException("ResetPasswordCode", InvalidCodeMessage);
        }

        var identityPasswordResetToken = await userManager.GeneratePasswordResetTokenAsync(user);

        var result = await userManager.ResetPasswordAsync(user, identityPasswordResetToken, request.ResetPasswordRequest.Password);

        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors.Select(e => new CustomExceptions.ValidationError("Password", e.Description)).ToArray());
        }

        await identityService.DeleteResetPasswordCodesAsync(user.Id);
        await identityService.LogoutUserAsync(user.Id, cancellationToken);

        await emailService.SendEmailAsync(
            user.Email,
$"{user.FirstName} {user.LastName}",
            "Reset password success",
            "Your password was successfully reseated");
    }
}

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.ResetPasswordRequest.Email)
            .NotEmpty()
            .EmailAddress()
            .WithName(x => nameof(x.ResetPasswordRequest.Email));

        RuleFor(x => x.ResetPasswordRequest.ResetPasswordCode)
            .NotEmpty()
            .WithName(x => nameof(x.ResetPasswordRequest.ResetPasswordCode));

        RuleFor(x => x.ResetPasswordRequest.Password)
            .NotEmpty()
            .Length(8, 50)
            .WithName(x => nameof(x.ResetPasswordRequest.Password));

        RuleFor(x => x.ResetPasswordRequest.ConfirmPassword)
            .NotEmpty()
            .Equal(x => x.ResetPasswordRequest.Password)
            .WithName(x => nameof(x.ResetPasswordRequest.ConfirmPassword))
            .WithMessage("Passwords do not match");
    }
}
