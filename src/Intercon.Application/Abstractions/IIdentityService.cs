using Intercon.Domain.Entities;
using Intercon.Domain.Identity;

namespace Intercon.Application.Abstractions;

public interface IIdentityService
{
    Task<Tokens> LoginUserAsync(string email, string password, CancellationToken cancellationToken);
    Task<Tokens> ChangePasswordAsync(int userId, string currentPassword, string newPassword, CancellationToken cancellationToken);
    Task<Tokens> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutUserAsync(int userId, CancellationToken cancellationToken);
    Task<string> GenerateResetPasswordCodeAsync(int userId);
    Task<bool> VerifyResetPasswordCode(int userId, string resetPasswordCode, bool consume);
    Task DeleteResetPasswordCodesAsync(int userId);
}
