using FluentValidation;
using ValidationException = Intercon.Application.CustomExceptions.ValidationException;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.UsersManagement.BanUser;

public sealed record BanUserCommand(int ActorId, Role ActorRole, int UserId, string? Reason) : ICommand;

internal sealed class BanUserCommandHandler(
    IUserRepository userRepository,
    IIdentityService identityService) : ICommandHandler<BanUserCommand>
{
    public async Task Handle(BanUserCommand command, CancellationToken cancellationToken)
    {
        if (command.ActorId == command.UserId)
        {
            throw new ValidationException("userId", "You can not ban yourself");
        }

        var user = await userRepository.GetUserByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User");

        if (!ModerationRules.CanModerate(command.ActorRole, user.Role))
        {
            throw new ForbiddenException("You are not allowed to ban this user");
        }

        var reason = command.Reason?.Trim();
        await userRepository.SetBanAsync(
            user.Id,
            true,
            reason is { Length: > 500 } ? reason[..500] : reason,
            cancellationToken);

        await identityService.LogoutUserAsync(user.Id, cancellationToken);
    }
}

public sealed class BanUserCommandValidator : FluentValidation.AbstractValidator<BanUserCommand>
{
    public BanUserCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
