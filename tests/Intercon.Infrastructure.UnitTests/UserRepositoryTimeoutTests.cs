using Intercon.Application.Abstractions;
using Intercon.Domain.Entities;
using Intercon.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Intercon.Infrastructure.UnitTests;

public class UserRepositoryTimeoutTests : IDisposable
{
    private readonly SqliteTestDb _db = new();
    private readonly UserRepository _repository;

    public UserRepositoryTimeoutTests()
    {
        var userManager = Substitute.For<UserManager<User>>(
            Substitute.For<IUserStore<User>>(), null, null, null, null, null, null, null, null);
        _repository = new UserRepository(_db.Context, userManager);
    }

    private Task<User> Reload(int id) => _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == id);

    [Fact]
    public async Task SetTimeout_StoresStateAndClearTimeout_ResetsIt()
    {
        var user = _db.AddUser("t");
        var until = DateTime.UtcNow.AddHours(24);

        await _repository.SetTimeoutAsync(user.Id, until, "spam", default);
        var timedOut = await Reload(user.Id);

        Assert.True(timedOut.IsTimedOut);
        Assert.Equal("spam", timedOut.TimeoutReason);
        Assert.NotNull(timedOut.TimeoutAt);
        Assert.Equal(until, timedOut.TimeoutUntil!.Value, TimeSpan.FromSeconds(1));

        await _repository.ClearTimeoutAsync(user.Id, default);
        var cleared = await Reload(user.Id);

        Assert.False(cleared.IsTimedOut);
        Assert.Null(cleared.TimeoutUntil);
        Assert.Null(cleared.TimeoutReason);
        Assert.Null(cleared.TimeoutAt);
    }

    [Fact]
    public async Task SetTimeout_WithoutExpiry_LeavesUntilNull_AndOtherUsersUntouched()
    {
        var user = _db.AddUser("a");
        var other = _db.AddUser("b");

        await _repository.SetTimeoutAsync(user.Id, null, "abuse", default);

        Assert.Null((await Reload(user.Id)).TimeoutUntil);
        Assert.True((await Reload(user.Id)).IsTimedOut);
        Assert.False((await Reload(other.Id)).IsTimedOut);
    }

    public void Dispose() => _db.Dispose();
}
