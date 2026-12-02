using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.UsersManagement.AdminDeleteUser;

public sealed record AdminDeleteUserCommand(int ActorId, int UserId) : ICommand;

internal sealed class AdminDeleteUserCommandHandler(
    IUserRepository userRepository,
    IBusinessRepository businessRepository,
    IReportRepository reportRepository,
    IBlobStorage blobStorage) : ICommandHandler<AdminDeleteUserCommand>
{
    public async Task Handle(AdminDeleteUserCommand command, CancellationToken cancellationToken)
    {
        if (command.ActorId == command.UserId)
        {
            throw new ValidationException("userId", "You can not delete yourself");
        }

        var user = await userRepository.GetUserByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User");

        var paths = new List<string>();
        foreach (var business in await businessRepository.GetBusinessesByUserIdAsync(user.Id, cancellationToken))
        {
            await reportRepository.CloseOpenForBusinessAsync(
                business.Id, ReportResolution.ContentDeleted, command.ActorId, cancellationToken);
            paths.AddRange(await businessRepository.DeleteBusinessAsync(business.Id, cancellationToken));
        }

        if (user.Avatar is not null) paths.Add(user.Avatar.Path);

        await userRepository.DeleteUserWithContentAsync(user.Id, cancellationToken);

        foreach (var path in paths) await blobStorage.DeleteAsync(path, cancellationToken);
    }
}
