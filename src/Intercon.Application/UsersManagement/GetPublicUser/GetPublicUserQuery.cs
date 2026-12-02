using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Application.Extensions.Mappers;

namespace Intercon.Application.UsersManagement.GetPublicUser;

public sealed record GetPublicUserQuery(int Id) : IQuery<UserPublicDetailsDto?>;

public sealed class GetPublicUserQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetPublicUserQuery, UserPublicDetailsDto?>
{
    public async Task<UserPublicDetailsDto?> Handle(GetPublicUserQuery query, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserByIdAsync(query.Id, cancellationToken);

        return user?.ToUserPublicDetailsDto();
    }
}
