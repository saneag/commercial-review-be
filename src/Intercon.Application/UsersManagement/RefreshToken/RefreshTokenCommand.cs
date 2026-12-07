using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Identity;

namespace Intercon.Application.UsersManagement.RefreshToken;

public record RefreshTokenCommand(string RefreshToken) : ICommand<Tokens>;

internal sealed class RefreshTokenCommandHandler
    (IIdentityService identityService) : ICommandHandler<RefreshTokenCommand, Tokens>
{
    public async Task<Tokens> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
    {
        var newJwtToken = await identityService
            .RefreshTokenAsync(command.RefreshToken, cancellationToken);

        return newJwtToken;
    }
}
