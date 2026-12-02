using Intercon.Application.Abstractions;
using Intercon.Application.Exceptions;
using Intercon.Application.Options;
using Intercon.Domain.Entities;
using Intercon.Domain.Identity;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace Intercon.Infrastructure.UnitTests;

public class IdentityServiceBanTests : IDisposable
{
    private const string Password = "Passw0rd!";

    private readonly SqliteTestDb _db = new();
    private readonly UserManager<User> _userManager = Substitute.For<UserManager<User>>(
        Substitute.For<IUserStore<User>>(), null, null, null, null, null, null, null, null);
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IdentityService _service;

    public IdentityServiceBanTests()
    {
        _tokens.CreateTokens(Arg.Any<int>(), Arg.Any<int>())
            .Returns(new Tokens { AccessToken = "access", RefreshToken = "refresh" });
        _service = new IdentityService(
            _db.Context, _userManager, _tokens,
            Microsoft.Extensions.Options.Options.Create(new ResetPasswordSettings { CodeExpirationTimeInMinutes = 15 }),
            Microsoft.Extensions.Options.Options.Create(new JwtTokenSettings { SymmetricSecurityKey = new string('k', 32) }));
    }

    private void SignIn(User user, bool passwordIsValid)
    {
        _userManager.FindByEmailAsync(user.Email).Returns(user);
        _userManager.CheckPasswordAsync(user, Password).Returns(passwordIsValid);
    }

    [Fact]
    public async Task Login_BannedUserWithCorrectPassword_IsSuspendedAndGetsNoTokens()
    {
        var user = _db.AddUser("banned", isBanned: true);
        SignIn(user, passwordIsValid: true);

        await Assert.ThrowsAsync<AccountSuspendedException>(
            () => _service.LoginUserAsync(user.Email, Password, default));

        _tokens.DidNotReceive().CreateTokens(Arg.Any<int>(), Arg.Any<int>());
        Assert.Empty(_db.Context.RefreshTokens);
    }

    [Fact]
    public async Task Login_BannedUserWithWrongPassword_DoesNotRevealTheBan()
    {
        var user = _db.AddUser("banned", isBanned: true);
        SignIn(user, passwordIsValid: false);

        var error = await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _service.LoginUserAsync(user.Email, Password, default));

        Assert.Equal("Bad credentials", Assert.Single(error.Errors).ErrorMessage);
    }

    [Fact]
    public async Task Login_ActiveUser_GetsTokensAndRefreshTokenIsStored()
    {
        var user = _db.AddUser("active");
        SignIn(user, passwordIsValid: true);

        var result = await _service.LoginUserAsync(user.Email, Password, default);

        Assert.Equal("refresh", result.RefreshToken);
        var stored = Assert.Single(_db.Context.RefreshTokens).Token;
        Assert.NotEqual("refresh", stored);
        Assert.Equal(Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData("refresh"u8)), stored);
    }

    [Fact]
    public async Task Refresh_WithRawToken_RotatesStoredHash()
    {
        var user = _db.AddUser("active");
        SignIn(user, passwordIsValid: true);
        await _service.LoginUserAsync(user.Email, Password, default);
        _tokens.CreateTokens(Arg.Any<int>(), Arg.Any<int>())
            .Returns(new Tokens { AccessToken = "access2", RefreshToken = "refresh2" });

        var result = await _service.RefreshTokenAsync("refresh", default);

        Assert.Equal("refresh2", result.RefreshToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RefreshTokenAsync("refresh", default));
    }

    [Fact]
    public async Task Login_LockedOutUser_IsRejectedEvenWithCorrectPassword()
    {
        var user = _db.AddUser("locked");
        SignIn(user, passwordIsValid: true);
        _userManager.IsLockedOutAsync(user).Returns(true);

        var error = await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _service.LoginUserAsync(user.Email, Password, default));

        Assert.Equal("Bad credentials", Assert.Single(error.Errors).ErrorMessage);
        _tokens.DidNotReceive().CreateTokens(Arg.Any<int>(), Arg.Any<int>());
    }

    [Fact]
    public async Task Login_WrongPassword_CountsAFailedAccess()
    {
        var user = _db.AddUser("active");
        SignIn(user, passwordIsValid: false);

        await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _service.LoginUserAsync(user.Email, Password, default));

        await _userManager.Received(1).AccessFailedAsync(user);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_CountsAFailedAttemptAndChangesNothing()
    {
        var user = _db.AddUser("cp");
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.CheckPasswordAsync(user, "wrong").Returns(false);

        var error = await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _service.ChangePasswordAsync(user.Id, "wrong", "new-password", default));

        var item = Assert.Single(error.Errors);
        Assert.Equal("currentPassword", item.PropertyName);
        Assert.Equal("Current password is incorrect", item.ErrorMessage);
        await _userManager.Received(1).AccessFailedAsync(user);
        await _userManager.DidNotReceiveWithAnyArgs().ChangePasswordAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ChangePassword_LockedOutUser_GetsTheSameAnswerWithoutCheckingThePassword()
    {
        var user = _db.AddUser("cp-locked");
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.IsLockedOutAsync(user).Returns(true);

        var error = await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _service.ChangePasswordAsync(user.Id, Password, "new-password", default));

        Assert.Equal("Current password is incorrect", Assert.Single(error.Errors).ErrorMessage);
        await _userManager.DidNotReceiveWithAnyArgs().CheckPasswordAsync(default!, default!);
    }

    [Fact]
    public async Task ChangePassword_BannedUser_IsRejected()
    {
        var user = _db.AddUser("cp-banned", isBanned: true);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);

        await Assert.ThrowsAsync<AccountSuspendedException>(
            () => _service.ChangePasswordAsync(user.Id, Password, "new-password", default));

        await _userManager.DidNotReceiveWithAnyArgs().ChangePasswordAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ChangePassword_Success_RevokesOldTokensAndReturnsFreshPair()
    {
        var user = _db.AddUser("cp-ok");
        _db.Context.RefreshTokens.Add(new RefreshToken { Token = "old-hash-1", UserId = user.Id });
        _db.Context.RefreshTokens.Add(new RefreshToken { Token = "old-hash-2", UserId = user.Id });
        await _db.Context.SaveChangesAsync();
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.CheckPasswordAsync(user, Password).Returns(true);
        _userManager.ChangePasswordAsync(user, Password, "new-password").Returns(IdentityResult.Success);

        var result = await _service.ChangePasswordAsync(user.Id, Password, "new-password", default);

        Assert.Equal("refresh", result.RefreshToken);
        var stored = Assert.Single(_db.Context.RefreshTokens.ToList()).Token;
        Assert.Equal(Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData("refresh"u8)), stored);
        await _userManager.Received(1).ResetAccessFailedCountAsync(user);
        await _userManager.DidNotReceive().AccessFailedAsync(user);
    }

    [Fact]
    public async Task ResetCode_IsStoredHashed_AndInvalidatedAfterFiveWrongAttempts()
    {
        var user = _db.AddUser("reset");
        var code = await _service.GenerateResetPasswordCodeAsync(user.Id);

        Assert.Matches("^[0-9]{6}$", code);
        Assert.NotEqual(code, Assert.Single(_db.Context.ResetPasswordCodes).Code);

        for (var i = 0; i < IdentityService.MaxResetCodeAttempts; i++)
        {
            Assert.False(await _service.VerifyResetPasswordCode(user.Id, "bad", consume: false));
        }

        Assert.Empty(_db.Context.ResetPasswordCodes);
        Assert.False(await _service.VerifyResetPasswordCode(user.Id, code, consume: false));
    }

    [Fact]
    public async Task ResetCode_IsBoundToUser_AndConsumedOnSuccess()
    {
        var owner = _db.AddUser("owner");
        var other = _db.AddUser("other");
        var code = await _service.GenerateResetPasswordCodeAsync(owner.Id);

        Assert.False(await _service.VerifyResetPasswordCode(other.Id, code, consume: true));
        Assert.True(await _service.VerifyResetPasswordCode(owner.Id, code, consume: false));
        Assert.True(await _service.VerifyResetPasswordCode(owner.Id, code, consume: true));
        Assert.False(await _service.VerifyResetPasswordCode(owner.Id, code, consume: true));
    }

    [Fact]
    public async Task Refresh_BannedUser_IsRejected()
    {
        var user = _db.AddUser("banned", isBanned: true);
        _db.Context.RefreshTokens.Add(new RefreshToken { Token = "old", UserId = user.Id });
        await _db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RefreshTokenAsync("old", default));

        _tokens.DidNotReceive().CreateTokens(Arg.Any<int>(), Arg.Any<int>());
    }

    public void Dispose() => _db.Dispose();
}
