using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.UsersManagement.UnbanUser;

public sealed record UnbanUserCommand(Role ActorRole, int UserId) : ICommand;

internal sealed class UnbanUserCommandHandler(IUserRepository userRepository) : ICommandHandler<UnbanUserCommand>
{
    public async Task Handle(UnbanUserCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User");

        if (!ModerationRules.CanModerate(command.ActorRole, user.Role))
        {
            throw new ForbiddenException("You are not allowed to unban this user");
        }

        await userRepository.SetBanAsync(user.Id, false, null, cancellationToken);
    }
}
