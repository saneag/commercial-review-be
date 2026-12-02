using Intercon.Application.UsersManagement.EditUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;

namespace Intercon.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetUserByIdAsync(int id, CancellationToken cancellationToken);
    Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken);
    Task<bool> CreateUserAsync(User newUser, string password, CancellationToken cancellationToken);
    Task<User?> UpdateUserAsync(EditUser newUserData, CancellationToken cancellationToken);
    Task<bool> DeleteUserAsync(int id, CancellationToken cancellationToken);
    Task<bool> UserExistsAsync(int id, CancellationToken cancellationToken);
    Task<bool> UserEmailExistsAsync(string userEmail, CancellationToken cancellationToken);
    Task<bool> NewUserEmailIsFreeAsync(int userId, string userEmail, CancellationToken cancellationToken);
    Task<int> GetUserIdByEmailAsync(string email, CancellationToken cancellationToken);
    Task<PaginatedList<User>> GetPagedForAdminAsync(AdminUserParameters parameters, CancellationToken cancellationToken);
    Task SetBanAsync(int userId, bool isBanned, string? reason, CancellationToken cancellationToken);
    Task SetTimeoutAsync(int userId, DateTime? until, string reason, CancellationToken cancellationToken);
    Task ClearTimeoutAsync(int userId, CancellationToken cancellationToken);
    Task SetRoleAsync(int userId, Role role, CancellationToken cancellationToken);
    Task DeleteUserWithContentAsync(int userId, CancellationToken cancellationToken);
    Task<int?> GetAvatarIdIfExistsAsync(int userId, CancellationToken cancellationToken);
}