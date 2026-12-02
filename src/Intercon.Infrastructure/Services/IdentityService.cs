using Intercon.Application.Abstractions;
using Intercon.Application.Exceptions;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Identity;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Intercon.Infrastructure.Services;

public class IdentityService(
    InterconDbContext context,
    UserManager<User> userManager,
    ITokenService tokenService,
    IOptions<ResetPasswordSettings> resetPasswordSettings) : IIdentityService
{
    private readonly ResetPasswordSettings _resetPasswordSettings = resetPasswordSettings.Value;

    public async Task<Tokens> LoginUserAsync(string email, string password, CancellationToken cancellationToken)
    {
        var userDb = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException("Bad credentials");

        var isPasswordValid = await userManager.CheckPasswordAsync(userDb, password);

        if (!isPasswordValid)
        {
            throw new InvalidOperationException("Bad credentials");
        }

        if (userDb.IsBanned)
        {
            throw new AccountSuspendedException();
        }

        var tokens = tokenService.CreateTokens(userDb.Id, (int)userDb.Role);

        var userRefreshTokenDb = await context.RefreshTokens.FirstOrDefaultAsync(
                x => x.UserId == userDb.Id,
                cancellationToken);

        if (userRefreshTokenDb != null)
        {
            userRefreshTokenDb.Token = tokens.RefreshToken;

            userRefreshTokenDb.UpdatedDate = DateTime.UtcNow;
        }
        else
        {
            var userRefreshToken = new RefreshToken()
            {
                Token = tokens.RefreshToken,
                UserId = userDb.Id
            };

            context.RefreshTokens.Add(userRefreshToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return tokens;
    }

    public async Task<Tokens> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var refreshTokenFromDb = await context.RefreshTokens.FirstOrDefaultAsync(
            x => x.Token == refreshToken && x.IsActive,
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

        // Refresh tokens are single-use: only the request that still holds the current one may rotate it.
        var rotated = await context.RefreshTokens
            .Where(x => x.Id == refreshTokenFromDb.Id && x.Token == refreshToken)
            .ExecuteUpdateAsync(
                x => x.SetProperty(t => t.Token, newJwtToken.RefreshToken)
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
        await context.RefreshTokens
            .Where(x => x.Token == refreshToken)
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
        var random = new Random();
        var resetPasswordCode = random.Next(100000, 999999).ToString();

        await context.ResetPasswordCodes.AddAsync(new ResetPasswordCode()
        {
            UserId = userId,
            Code = resetPasswordCode,
            ValidUntilDate = DateTime.UtcNow + TimeSpan.FromMinutes(_resetPasswordSettings.CodeExpirationTimeInMinutes)
        });

        await context.SaveChangesAsync();

        return resetPasswordCode;
    }

    public async Task<bool> VerifyResetPasswordCode(int userId, string resetPasswordCode)
    {
        var code = await context.ResetPasswordCodes.FirstOrDefaultAsync(
            x => x.UserId == userId
            && x.Code == resetPasswordCode
            && x.ValidUntilDate > DateTime.UtcNow);

        if (code == null) return false;

        context.ResetPasswordCodes.Remove(code);
        await context.SaveChangesAsync();

        return true;
    }
    public async Task<bool> VerifyResetPasswordCode(string resetPasswordCode)
    {
        var code = await context.ResetPasswordCodes.FirstOrDefaultAsync(
            x => x.Code == resetPasswordCode
                 && x.ValidUntilDate > DateTime.UtcNow);

        return code != null;
    }
}