using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Domain.Identity;

namespace Intercon.Application.UsersManagement.ChangePassword;

public sealed record ChangePasswordCommand(int UserId, ChangePasswordRequest Data) : ICommand<Tokens>;

internal sealed class ChangePasswordCommandHandler(IIdentityService identityService)
    : ICommandHandler<ChangePasswordCommand, Tokens>
{
    public Task<Tokens> Handle(ChangePasswordCommand command, CancellationToken cancellationToken) =>
        identityService.ChangePasswordAsync(
            command.UserId,
            command.Data.CurrentPassword,
            command.Data.NewPassword,
            cancellationToken);
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.Data.CurrentPassword)
            .NotEmpty()
            .WithName(x => nameof(x.Data.CurrentPassword));

        RuleFor(x => x.Data.NewPassword)
            .NotEmpty()
            .Length(8, 50)
            .WithName(x => nameof(x.Data.NewPassword));

        RuleFor(x => x.Data.NewPassword)
            .NotEqual(x => x.Data.CurrentPassword)
            .WithMessage("The new password must differ from the current password")
            .WithName(x => nameof(x.Data.NewPassword));

        RuleFor(x => x.Data.ConfirmPassword)
            .NotEmpty()
            .Equal(x => x.Data.NewPassword)
            .WithName(x => nameof(x.Data.ConfirmPassword))
            .WithMessage("Passwords do not match");
    }
}
