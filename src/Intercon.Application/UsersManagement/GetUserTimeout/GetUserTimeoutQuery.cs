using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.User;

namespace Intercon.Application.UsersManagement.GetUserTimeout;

public sealed record GetUserTimeoutQuery(int UserId) : IQuery<TimeoutDto?>;

internal sealed class GetUserTimeoutQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetUserTimeoutQuery, TimeoutDto?>
{
    public async Task<TimeoutDto?> Handle(GetUserTimeoutQuery query, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserByIdAsync(query.UserId, cancellationToken);

        return user is null ? null : UserTimeouts.ToDto(user, DateTime.UtcNow);
    }
}
