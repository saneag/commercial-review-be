using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;
using ValidationException = Intercon.Application.CustomExceptions.ValidationException;

namespace Intercon.Application.UsersManagement.LiftTimeout;

public sealed record LiftTimeoutCommand(int ActorId, Role ActorRole, int UserId) : ICommand;

internal sealed class LiftTimeoutCommandHandler(IUserRepository userRepository) : ICommandHandler<LiftTimeoutCommand>
{
    public async Task Handle(LiftTimeoutCommand command, CancellationToken cancellationToken)
    {
        if (command.ActorId == command.UserId)
        {
            throw new ValidationException("userId", "You can not lift your own timeout");
        }

        var user = await userRepository.GetUserByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User");

        if (!ModerationRules.CanModerate(command.ActorRole, user.Role))
        {
            throw new ForbiddenException("You are not allowed to lift the timeout of this user");
        }

        await userRepository.ClearTimeoutAsync(user.Id, cancellationToken);
    }
}
