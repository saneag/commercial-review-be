using Intercon.Application.Abstractions;
using Intercon.Application.Exceptions;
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
            Microsoft.Extensions.Options.Options.Create(new ResetPasswordSettings()));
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

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.LoginUserAsync(user.Email, Password, default));

        Assert.Equal("Bad credentials", error.Message);
    }

    [Fact]
    public async Task Login_ActiveUser_GetsTokensAndRefreshTokenIsStored()
    {
        var user = _db.AddUser("active");
        SignIn(user, passwordIsValid: true);

        var result = await _service.LoginUserAsync(user.Email, Password, default);

        Assert.Equal("refresh", result.RefreshToken);
        Assert.Equal("refresh", Assert.Single(_db.Context.RefreshTokens).Token);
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
