using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.UsersManagement.ChangeUserRole;

public sealed record ChangeUserRoleCommand(int ActorId, int UserId, int Role) : ICommand;

internal sealed class ChangeUserRoleCommandHandler(IUserRepository userRepository) : ICommandHandler<ChangeUserRoleCommand>
{
    public async Task Handle(ChangeUserRoleCommand command, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(Role), command.Role))
        {
            throw new ValidationException("role", "Unknown role");
        }

        if (command.ActorId == command.UserId)
        {
            throw new ValidationException("userId", "You can not change your own role");
        }

        if (!await userRepository.UserExistsAsync(command.UserId, cancellationToken))
        {
            throw new NotFoundException("User");
        }

        await userRepository.SetRoleAsync(command.UserId, (Role)command.Role, cancellationToken);
    }
}
