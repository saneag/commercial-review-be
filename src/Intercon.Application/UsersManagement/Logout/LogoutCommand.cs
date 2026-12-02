using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;

namespace Intercon.Application.UsersManagement.Logout;

public sealed record LogoutCommand(int UserId) : ICommand;

internal sealed class LogoutCommandHandler(
    IIdentityService identityService) : ICommandHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        await identityService.LogoutUserAsync(command.UserId, cancellationToken);
    }
}

public sealed record LogoutByRefreshTokenCommand(string RefreshToken) : ICommand;

internal sealed class LogoutByRefreshTokenCommandHandler(
    IIdentityService identityService) : ICommandHandler<LogoutByRefreshTokenCommand>
{
    public async Task Handle(LogoutByRefreshTokenCommand command, CancellationToken cancellationToken)
    {
        await identityService.LogoutByRefreshTokenAsync(command.RefreshToken, cancellationToken);
    }
}
