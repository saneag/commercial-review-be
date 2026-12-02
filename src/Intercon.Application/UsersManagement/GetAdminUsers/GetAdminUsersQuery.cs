using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Domain.Pagination;

namespace Intercon.Application.UsersManagement.GetAdminUsers;

public sealed record GetAdminUsersQuery(AdminUserParameters Parameters) : IQuery<PaginatedResponse<AdminUserDto>>;

internal sealed class GetAdminUsersQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetAdminUsersQuery, PaginatedResponse<AdminUserDto>>
{
    public async Task<PaginatedResponse<AdminUserDto>> Handle(GetAdminUsersQuery query, CancellationToken cancellationToken)
    {
        var users = await userRepository.GetPagedForAdminAsync(query.Parameters, cancellationToken);

        var now = DateTime.UtcNow;

        return new PaginatedResponse<AdminUserDto>
        {
            CurrentPage = users.CurrentPage,
            TotalPages = users.TotalPages,
            PageSize = users.PageSize,
            TotalCount = users.TotalCount,
            HasPrevious = users.HasPrevious,
            HasNext = users.HasNext,
            Items = users.Select(u => new AdminUserDto(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                (int)u.Role,
                u.IsBanned,
                u.BanReason,
                u.CreatedDate,
                UserTimeouts.ToDto(u, now))).ToList()
        };
    }
}
