using Intercon.Application.Abstractions;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Application.Options;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Identity;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace Intercon.Infrastructure.Services;

public class IdentityService(
    InterconDbContext context,
    UserManager<User> userManager,
    ITokenService tokenService,
    IOptions<ResetPasswordSettings> resetPasswordSettings,
    IOptions<JwtTokenSettings> jwtTokenSettings) : IIdentityService
{
    public const int MaxResetCodeAttempts = 5;

    private readonly ResetPasswordSettings _resetPasswordSettings = resetPasswordSettings.Value;
    private readonly byte[] _pepper = Encoding.UTF8.GetBytes(jwtTokenSettings.Value.SymmetricSecurityKey);

    private static ValidationException BadCredentials() =>
        new([new ValidationError("Login", "Bad credentials")]);

    private static ValidationException WrongCurrentPassword() =>
        new("currentPassword", "Current password is incorrect");

    public async Task<Tokens> LoginUserAsync(string email, string password, CancellationToken cancellationToken)
    {
        var userDb = await userManager.FindByEmailAsync(email)
            ?? throw BadCredentials();

        // A locked-out account gets the same answer as a wrong password.
        if (await userManager.IsLockedOutAsync(userDb))
        {
            throw BadCredentials();
        }

        var isPasswordValid = await userManager.CheckPasswordAsync(userDb, password);

        if (!isPasswordValid)
        {
            await userManager.AccessFailedAsync(userDb);

            throw BadCredentials();
        }

        await userManager.ResetAccessFailedCountAsync(userDb);

        if (userDb.IsBanned)
        {
            throw new AccountSuspendedException();
        }

        var tokens = tokenService.CreateTokens(userDb.Id, (int)userDb.Role);
        var tokenHash = HashRefreshToken(tokens.RefreshToken);

        var userRefreshTokenDb = await context.RefreshTokens.FirstOrDefaultAsync(
                x => x.UserId == userDb.Id,
                cancellationToken);

        if (userRefreshTokenDb != null)
        {
            userRefreshTokenDb.Token = tokenHash;

            userRefreshTokenDb.UpdatedDate = DateTime.UtcNow;
        }
        else
        {
            var userRefreshToken = new RefreshToken()
            {
                Token = tokenHash,
                UserId = userDb.Id
            };

            context.RefreshTokens.Add(userRefreshToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return tokens;
    }

    public async Task<Tokens> ChangePasswordAsync(
        int userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var userDb = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("User not found");

        if (userDb.IsBanned)
        {
            throw new AccountSuspendedException();
        }

        // A locked-out account gets the same answer as a wrong password.
        if (await userManager.IsLockedOutAsync(userDb))
        {
            throw WrongCurrentPassword();
        }

        if (!await userManager.CheckPasswordAsync(userDb, currentPassword))
        {
            await userManager.AccessFailedAsync(userDb);

            throw WrongCurrentPassword();
        }

        var result = await userManager.ChangePasswordAsync(userDb, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors.Select(e => new ValidationError("newPassword", e.Description)).ToArray());
        }

        await userManager.ResetAccessFailedCountAsync(userDb);

        await context.RefreshTokens
            .Where(x => x.UserId == userDb.Id)
            .ExecuteDeleteAsync(cancellationToken);

        var tokens = tokenService.CreateTokens(userDb.Id, (int)userDb.Role);

        context.RefreshTokens.Add(new RefreshToken
        {
            Token = HashRefreshToken(tokens.RefreshToken),
            UserId = userDb.Id
        });

        await context.SaveChangesAsync(cancellationToken);

        return tokens;
    }

    public async Task<Tokens> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var presentedHash = HashRefreshToken(refreshToken);

        var refreshTokenFromDb = await context.RefreshTokens.FirstOrDefaultAsync(
            x => x.Token == presentedHash && x.IsActive,
            cancellationToken) ?? throw new InvalidOperationException("Invalid refresh token");

        var user = await context.Users
                       .Where(x => x.Id == refreshTokenFromDb.UserId)
                       .Select(x => new { x.Role, x.IsBanned })
                       .FirstOrDefaultAsync(cancellationToken);

        if (user is null || user.IsBanned)
        {
            throw new InvalidOperationException("Invalid refresh token");
        }

        var newJwtToken = tokenService.CreateTokens(refreshTokenFromDb.UserId, (int)user.Role)
            ?? throw new InvalidOperationException("Invalid attempt to create token");
        var newHash = HashRefreshToken(newJwtToken.RefreshToken);

        // Refresh tokens are single-use: only the request that still holds the current one may rotate it.
        var rotated = await context.RefreshTokens
            .Where(x => x.Id == refreshTokenFromDb.Id && x.Token == presentedHash)
            .ExecuteUpdateAsync(
                x => x.SetProperty(t => t.Token, newHash)
                      .SetProperty(t => t.UpdatedDate, DateTime.UtcNow),
                cancellationToken);

        if (rotated == 0)
        {
            throw new InvalidOperationException("Invalid refresh token");
        }

        return newJwtToken;
    }

    public async Task LogoutByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var presentedHash = HashRefreshToken(refreshToken);

        await context.RefreshTokens
            .Where(x => x.Token == presentedHash)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task LogoutUserAsync(int userId, CancellationToken cancellationToken)
    {
        await context.RefreshTokens
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<string> GenerateResetPasswordCodeAsync(int userId)
    {
        var resetPasswordCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        await DeleteResetPasswordCodesAsync(userId);

        await context.ResetPasswordCodes.AddAsync(new ResetPasswordCode()
        {
            UserId = userId,
            Code = HashResetCode(userId, resetPasswordCode),
            ValidUntilDate = DateTime.UtcNow + TimeSpan.FromMinutes(_resetPasswordSettings.CodeExpirationTimeInMinutes)
        });

        await context.SaveChangesAsync();

        return resetPasswordCode;
    }

    public async Task<bool> VerifyResetPasswordCode(int userId, string resetPasswordCode, bool consume)
    {
        var code = await context.ResetPasswordCodes.FirstOrDefaultAsync(
            x => x.UserId == userId
            && x.ValidUntilDate > DateTime.UtcNow
            && x.FailedAttempts < MaxResetCodeAttempts);

        if (code == null) return false;

        var expected = Encoding.UTF8.GetBytes(code.Code);
        var actual = Encoding.UTF8.GetBytes(HashResetCode(userId, resetPasswordCode ?? string.Empty));

        if (CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            if (consume)
            {
                context.ResetPasswordCodes.Remove(code);
                await context.SaveChangesAsync();
            }

            return true;
        }

        await context.ResetPasswordCodes
            .Where(x => x.Id == code.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.FailedAttempts, c => c.FailedAttempts + 1));

        await context.ResetPasswordCodes
            .Where(x => x.Id == code.Id && x.FailedAttempts >= MaxResetCodeAttempts)
            .ExecuteDeleteAsync();

        return false;
    }

    public async Task DeleteResetPasswordCodesAsync(int userId)
    {
        await context.ResetPasswordCodes
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync();
    }

    private static string HashRefreshToken(string refreshToken) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    private string HashResetCode(int userId, string code) =>
        Convert.ToBase64String(HMACSHA256.HashData(_pepper, Encoding.UTF8.GetBytes($"{userId}:{code}")));
}
